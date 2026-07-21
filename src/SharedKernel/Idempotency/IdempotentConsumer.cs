using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace SharedKernel.Idempotency;

/// <summary>
/// Base class for idempotent Pub/Sub consumers.
/// Writes idempotency_key into processed_messages table in the SAME transaction as the effect.
/// On duplicate: catches unique constraint violation, acks the message, skips processing.
/// </summary>
public abstract class IdempotentConsumer<TDbContext>(
    TDbContext db,
    ILogger logger) where TDbContext : DbContext, IIdempotencyDbContext
{
    protected abstract Task ApplyEffect(string payload, CancellationToken ct);

    public async Task HandleAsync(string idempotencyKey, string payload, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        try
        {
            db.ProcessedMessages.Add(new ProcessedMessage { IdempotencyKey = idempotencyKey });
            await db.SaveChangesAsync(ct);

            await ApplyEffect(payload, ct);
            await tx.CommitAsync(ct);

            logger.LogInformation("Processed message {Key}", idempotencyKey);
        }
        catch (DbUpdateException e) when (e.InnerException?.Message.Contains("duplicate") == true
                                          || e.InnerException?.Message.Contains("unique") == true)
        {
            await tx.RollbackAsync(ct);
            logger.LogInformation("Duplicate message {Key} -- skipped", idempotencyKey);
        }
    }
}

public interface IIdempotencyDbContext
{
    DbSet<ProcessedMessage> ProcessedMessages { get; }
}
