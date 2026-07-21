using System.Text.Json;
using Microsoft.Extensions.Logging;
using PaymentService.Data;
using PaymentService.Models;
using SharedKernel.Idempotency;
using SharedKernel.Outbox;

namespace PaymentService.Consumers;

/// <summary>
/// Idempotent consumer: processes OrderPlaced events exactly once.
/// Authorizes payment, writes result + outbox event in one transaction.
/// </summary>
public sealed class OrderPlacedConsumer(
    PaymentDbContext db,
    ILogger<OrderPlacedConsumer> logger) : IdempotentConsumer<PaymentDbContext>(db, logger)
{
    protected override async Task ApplyEffect(string payload, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<OrderPlacedEvent>(payload);
        if (evt is null) return;

        var payment = new Payment
        {
            OrderId = evt.Id,
            TenantId = evt.TenantId,
            Amount = evt.Total,
            IdempotencyKey = $"pay-{evt.Id}"
        };

        // Simulate payment provider call with idempotency key
        var authorized = evt.Total < 10000; // simplified
        if (authorized)
        {
            payment.Authorize($"txn_{Guid.NewGuid():N}");
        }
        else
        {
            payment.Fail();
        }

        db.Payments.Add(payment);

        // Outbox: emit PaymentAuthorized or PaymentFailed in same transaction
        var headers = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["tenant_id"] = evt.TenantId,
            ["idempotency_key"] = payment.IdempotencyKey!
        });

        db.OutboxEvents.Add(new OutboxEvent
        {
            Aggregate = "payment",
            EventType = authorized ? "PaymentAuthorized" : "PaymentFailed",
            Payload = JsonSerializer.Serialize(new
            {
                EventType = authorized ? "PaymentAuthorized" : "PaymentFailed",
                OrderId = evt.Id,
                PaymentId = payment.Id.ToString()
            }),
            Headers = headers
        });

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Payment {PaymentId} for order {OrderId}: {Status}",
            payment.Id, evt.Id, payment.Status);
    }
}

internal record OrderPlacedEvent(Guid Id, string CustomerId, string TenantId, decimal Total);
