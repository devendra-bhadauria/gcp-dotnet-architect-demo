namespace SharedKernel.MultiTenancy;

public sealed class TenantContext
{
    public string TenantId { get; init; } = default!;
    public string TenantTier { get; init; } = "standard";
}
