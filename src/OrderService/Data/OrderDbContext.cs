using Microsoft.EntityFrameworkCore;
using OrderService.Models;
using SharedKernel.Idempotency;
using SharedKernel.MultiTenancy;
using SharedKernel.Outbox;

namespace OrderService.Data;

public class OrderDbContext(
    DbContextOptions<OrderDbContext> options,
    TenantContext? tenantContext = null) : DbContext(options), IOutboxDbContext, IIdempotencyDbContext
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasIndex(o => o.IdempotencyKey).IsUnique().HasFilter("idempotency_key IS NOT NULL");
            e.HasIndex(o => o.TenantId);
            e.Property(o => o.RowVersion).IsRowVersion();
            e.Property(o => o.Total).HasPrecision(18, 2);
        });

        modelBuilder.Entity<OrderItem>(e =>
        {
            e.HasKey(i => i.Id);
            e.Property(i => i.UnitPrice).HasPrecision(18, 2);
        });

        // Outbox table
        modelBuilder.Entity<OutboxEvent>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.Id).UseIdentityColumn();
            e.HasIndex(o => o.Id).HasFilter("published_at IS NULL");
        });

        // Idempotency table
        modelBuilder.Entity<ProcessedMessage>(e =>
        {
            e.HasKey(p => p.IdempotencyKey);
        });

        // Multi-tenant query filter — every query filters by tenant_id
        if (tenantContext is not null)
            modelBuilder.ApplyTenantFilter(tenantContext.TenantId);
    }
}
