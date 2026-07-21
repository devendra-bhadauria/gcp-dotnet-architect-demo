using Microsoft.EntityFrameworkCore;
using PaymentService.Models;
using SharedKernel.Idempotency;
using SharedKernel.MultiTenancy;
using SharedKernel.Outbox;

namespace PaymentService.Data;

public class PaymentDbContext(
    DbContextOptions<PaymentDbContext> options,
    TenantContext? tenantContext = null) : DbContext(options), IOutboxDbContext, IIdempotencyDbContext
{
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<ProcessedMessage> ProcessedMessages => Set<ProcessedMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Payment>(e =>
        {
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.IdempotencyKey).IsUnique().HasFilter("idempotency_key IS NOT NULL");
            e.HasIndex(p => p.TenantId);
            e.Property(p => p.Amount).HasPrecision(18, 2);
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
