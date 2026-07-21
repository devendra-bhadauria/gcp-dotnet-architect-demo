using Microsoft.EntityFrameworkCore;
using InventoryService.Models;
using SharedKernel.Idempotency;
using SharedKernel.MultiTenancy;
using SharedKernel.Outbox;

namespace InventoryService.Data;

public class InventoryDbContext(
    DbContextOptions<InventoryDbContext> options,
    TenantContext? tenantContext = null) : DbContext(options), IOutboxDbContext, IIdempotencyDbContext
{
    public DbSet<InventoryItem> Inventory => Set<InventoryItem>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItem>(e =>
        {
            e.HasKey(i => new { i.ProductId, i.TenantId });
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.HasKey(r => r.Id);
            e.HasIndex(r => r.OrderId);
        });

        modelBuilder.Entity<OutboxEvent>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.Id).UseIdentityColumn();
            e.HasIndex(o => o.Id).HasFilter("published_at IS NULL");
        });

        modelBuilder.Entity<ProcessedMessage>(e =>
        {
            e.HasKey(p => p.IdempotencyKey);
        });

        if (tenantContext is not null)
            modelBuilder.ApplyTenantFilter(tenantContext.TenantId);
    }
}
