using Google.Cloud.PubSub.V1;
using Google.Protobuf;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace SharedKernel.Outbox;

/// <summary>
/// Background service that polls the outbox table and publishes events to Pub/Sub.
/// Never dual-write: one local transaction writes state + event; this relay owns the publish.
/// </summary>
public sealed class OutboxRelayService(
    IServiceScopeFactory scopeFactory,
    PublisherClient publisher,
    ILogger<OutboxRelayService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var db = scope.ServiceProvider.GetRequiredService<IOutboxDbContext>();

                var pending = await db.OutboxEvents
                    .Where(e => e.PublishedAt == null)
                    .OrderBy(e => e.Id)
                    .Take(100)
                    .ToListAsync(ct);

                foreach (var evt in pending)
                {
                    var message = new PubsubMessage
                    {
                        Data = ByteString.CopyFromUtf8(evt.Payload),
                        Attributes =
                        {
                            ["event_type"] = evt.EventType,
                            ["aggregate"] = evt.Aggregate,
                            ["idempotency_key"] = evt.Id.ToString()
                        }
                    };

                    var headers = JsonSerializer.Deserialize<Dictionary<string, string>>(evt.Headers);
                    if (headers is not null)
                    {
                        foreach (var (key, value) in headers)
                            message.Attributes[key] = value;
                    }

                    await publisher.PublishAsync(message);
                    evt.MarkPublished();
                    await db.SaveChangesAsync(ct);

                    logger.LogInformation("Published outbox event {EventId} [{EventType}]", evt.Id, evt.EventType);
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Outbox relay error");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), ct);
        }
    }
}

public interface IOutboxDbContext
{
    DbSet<OutboxEvent> OutboxEvents { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
