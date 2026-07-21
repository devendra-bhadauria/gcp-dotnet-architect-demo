using SharedKernel.MultiTenancy;

namespace OrderService.Models;

public class Order : ITenantEntity
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string TenantId { get; set; } = default!;
    public string CustomerId { get; init; } = default!;
    public OrderStatus Status { get; private set; } = OrderStatus.Pending;
    public decimal Total { get; init; }
    public List<OrderItem> Items { get; init; } = [];
    public string? IdempotencyKey { get; init; }
    public string? PaymentId { get; private set; }
    public string? ReservationId { get; private set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? UpdatedAt { get; private set; }
    public uint RowVersion { get; private set; } // Optimistic concurrency

    public void Confirm(string paymentId)
    {
        Status = OrderStatus.Confirmed;
        PaymentId = paymentId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetReservation(string reservationId)
    {
        ReservationId = reservationId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        Status = OrderStatus.Cancelled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkPaid()
    {
        Status = OrderStatus.Paid;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void MarkShipped(string trackingNumber)
    {
        Status = OrderStatus.Shipped;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}

public class OrderItem
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string ProductId { get; init; } = default!;
    public string ProductName { get; init; } = default!;
    public int Quantity { get; init; }
    public decimal UnitPrice { get; init; }
}

public enum OrderStatus
{
    Pending,
    Confirmed,
    Paid,
    Shipped,
    Delivered,
    Cancelled
}
