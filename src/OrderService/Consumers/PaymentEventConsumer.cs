using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OrderService.Data;
using SharedKernel.Idempotency;
using System.Text.Json;

namespace OrderService.Consumers;

public sealed class PaymentEventConsumer(
    OrderDbContext db,
    ILogger<PaymentEventConsumer> logger) : IdempotentConsumer<OrderDbContext>(db, logger)
{
    protected override async Task ApplyEffect(string payload, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<PaymentEvent>(payload);
        if (evt is null) return;

        var order = await db.Orders.FindAsync([evt.OrderId], ct);
        if (order is null)
        {
            logger.LogWarning("Order {OrderId} not found for payment event", evt.OrderId);
            return;
        }

        switch (evt.EventType)
        {
            case "PaymentAuthorized":
                order.MarkPaid();
                logger.LogInformation("Order {OrderId} marked PAID", order.Id);
                break;

            case "PaymentFailed":
                order.Cancel();
                logger.LogWarning("Order {OrderId} cancelled due to payment failure", order.Id);
                break;
        }

        await db.SaveChangesAsync(ct);
    }
}

internal record PaymentEvent(string EventType, Guid OrderId, string? PaymentId);
