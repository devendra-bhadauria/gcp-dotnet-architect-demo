using SharedKernel.MultiTenancy;

namespace PaymentService.Models;

public class Payment : ITenantEntity
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string TenantId { get; set; } = default!;
    public Guid OrderId { get; init; }
    public decimal Amount { get; init; }
    public PaymentStatus Status { get; private set; } = PaymentStatus.Pending;
    public string? IdempotencyKey { get; init; }
    public string? ProviderTransactionId { get; private set; }
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;

    public void Authorize(string providerTxnId)
    {
        Status = PaymentStatus.Authorized;
        ProviderTransactionId = providerTxnId;
    }

    public void Fail() => Status = PaymentStatus.Failed;
    public void Void() => Status = PaymentStatus.Voided;
}

public enum PaymentStatus { Pending, Authorized, Failed, Voided }
