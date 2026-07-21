namespace InventoryService.Models;

public class Reservation
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid OrderId { get; init; }
    public string ProductId { get; init; } = default!;
    public int Quantity { get; init; }
    public ReservationStatus Status { get; private set; } = ReservationStatus.Active;
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public void Release() => Status = ReservationStatus.Released;
    public void Confirm() => Status = ReservationStatus.Confirmed;
}

public enum ReservationStatus { Active, Released, Confirmed }
