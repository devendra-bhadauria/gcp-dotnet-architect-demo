namespace SharedKernel.Outbox;

public class OutboxEvent
{
    public long Id { get; private set; }
    public string Aggregate { get; init; } = default!;
    public string EventType { get; init; } = default!;
    public string Payload { get; init; } = default!;
    public string Headers { get; init; } = "{}";
    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; private set; }

    public void MarkPublished() => PublishedAt = DateTimeOffset.UtcNow;
}
