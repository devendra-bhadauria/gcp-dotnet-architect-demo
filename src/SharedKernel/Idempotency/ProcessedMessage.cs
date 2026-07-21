namespace SharedKernel.Idempotency;

public class ProcessedMessage
{
    public string IdempotencyKey { get; init; } = default!;
    public DateTimeOffset ProcessedAt { get; init; } = DateTimeOffset.UtcNow;
}
