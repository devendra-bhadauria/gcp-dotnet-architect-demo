using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Data;
using OrderService.Models;
using SharedKernel.Outbox;

namespace OrderService.Saga;

public record OrderRequest(
    string CustomerId,
    string TenantId,
    List<OrderItemRequest> Items,
    string IdempotencyKey);

public record OrderItemRequest(string ProductId, string ProductName, int Quantity, decimal UnitPrice);

public record SagaResult(bool Success, Guid? OrderId = null, string? Error = null)
{
    public static SagaResult Ok(Guid orderId) => new(true, orderId);
    public static SagaResult Fail(string error) => new(false, Error: error);
}

/// <summary>
/// Saga orchestrator for place-order flow.
/// Steps: Create Order -> Authorize Payment -> Reserve Inventory -> Confirm
/// Each step has a compensating action for rollback in LIFO order.
/// </summary>
public sealed class PlaceOrderSaga(
    OrderDbContext db,
    ILogger<PlaceOrderSaga> logger)
{
    public async Task<SagaResult> ExecuteAsync(OrderRequest req, CancellationToken ct = default)
    {
        var order = new Order
        {
            TenantId = req.TenantId,
            CustomerId = req.CustomerId,
            IdempotencyKey = req.IdempotencyKey,
            Total = req.Items.Sum(i => i.Quantity * i.UnitPrice),
            Items = req.Items.Select(i => new OrderItem
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                Quantity = i.Quantity,
                UnitPrice = i.UnitPrice
            }).ToList()
        };

        var step = 0;

        try
        {
            // Step 1: Create order (PENDING) + outbox event in ONE transaction
            await using var tx = await db.Database.BeginTransactionAsync(ct);

            db.Orders.Add(order);

            var headers = JsonSerializer.Serialize(new Dictionary<string, string>
            {
                ["trace_id"] = System.Diagnostics.Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString(),
                ["tenant_id"] = req.TenantId,
                ["idempotency_key"] = req.IdempotencyKey
            });

            db.OutboxEvents.Add(new OutboxEvent
            {
                Aggregate = "order",
                EventType = "OrderPlaced",
                Payload = JsonSerializer.Serialize(new
                {
                    order.Id,
                    order.CustomerId,
                    order.TenantId,
                    order.Total,
                    Items = order.Items.Select(i => new { i.ProductId, i.Quantity })
                }),
                Headers = headers
            });

            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            step = 1;

            logger.LogInformation("Saga step 1 complete: Order {OrderId} created [PENDING]", order.Id);

            // Steps 2-4 happen asynchronously via events:
            // - OrderPlaced -> PaymentService authorizes -> emits PaymentAuthorized/PaymentFailed
            // - PaymentAuthorized -> InventoryService reserves -> emits InventoryReserved/InventoryReleased
            // - InventoryReserved -> OrderService confirms order
            // Compensations are triggered by failure events in LIFO order.

            return SagaResult.Ok(order.Id);
        }
        catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("unique") == true)
        {
            // Idempotent: order with this key already exists
            var existing = await db.Orders
                .FirstOrDefaultAsync(o => o.IdempotencyKey == req.IdempotencyKey, ct);

            if (existing is not null)
            {
                logger.LogInformation("Duplicate order request {Key}, returning existing {OrderId}",
                    req.IdempotencyKey, existing.Id);
                return SagaResult.Ok(existing.Id);
            }

            return SagaResult.Fail("Duplicate request");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Saga failed at step {Step} for order {IdempotencyKey}", step, req.IdempotencyKey);
            await CompensateAsync(order.Id, step, ct);
            return SagaResult.Fail(ex.Message);
        }
    }

    private async Task CompensateAsync(Guid orderId, int failedStep, CancellationToken ct)
    {
        // LIFO compensation
        if (failedStep >= 1)
        {
            var order = await db.Orders.FindAsync([orderId], ct);
            if (order is not null)
            {
                order.Cancel();
                await db.SaveChangesAsync(ct);
                logger.LogWarning("Compensated: cancelled order {OrderId}", orderId);
            }
        }
    }
}
