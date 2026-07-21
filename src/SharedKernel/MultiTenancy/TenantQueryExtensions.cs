using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace SharedKernel.MultiTenancy;

public interface ITenantEntity
{
    string TenantId { get; set; }
}

/// <summary>
/// Applies tenant_id global query filter to all entities implementing ITenantEntity.
/// Every query automatically filters by tenant -- data leak is impossible to forget.
/// In production, also enforce via Postgres row-level security policies.
/// </summary>
public static class TenantQueryExtensions
{
    public static void ApplyTenantFilter(this ModelBuilder modelBuilder, string tenantId)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType))
            {
                modelBuilder.Entity(entityType.ClrType)
                    .HasQueryFilter(BuildTenantFilter(entityType.ClrType, tenantId));
            }
        }
    }

    private static LambdaExpression BuildTenantFilter(Type entityType, string tenantId)
    {
        var param = Expression.Parameter(entityType, "e");
        var prop = Expression.Property(param, nameof(ITenantEntity.TenantId));
        var constant = Expression.Constant(tenantId);
        var body = Expression.Equal(prop, constant);
        return Expression.Lambda(body, param);
    }
}
