using SharedKernel.MultiTenancy;

namespace InventoryService.Models;

public class InventoryItem : ITenantEntity
{
    public string ProductId { get; init; } = default!;
    public string TenantId { get; set; } = default!;
    public int QuantityOnHand { get; private set; }
    public int QuantityReserved { get; private set; }

    public int Available => QuantityOnHand - QuantityReserved;

    public bool TryReserve(int quantity)
    {
        if (Available < quantity) return false;
        QuantityReserved += quantity;
        return true;
    }

    public void Release(int quantity)
    {
        QuantityReserved = Math.Max(0, QuantityReserved - quantity);
    }
}
