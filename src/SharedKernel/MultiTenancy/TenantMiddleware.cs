using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace SharedKernel.MultiTenancy;

/// <summary>
/// Extracts tenant context from JWT claims or X-Tenant-Id header.
/// Every request must have a tenant — no tenant, no access.
/// </summary>
public sealed class TenantMiddleware(RequestDelegate next, ILogger<TenantMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        // Skip tenant check for health endpoints
        if (context.Request.Path.StartsWithSegments("/healthz"))
        {
            await next(context);
            return;
        }

        var tenantId = context.Request.Headers["X-Tenant-Id"].FirstOrDefault()
                    ?? context.User.FindFirst("tenant_id")?.Value;

        if (string.IsNullOrEmpty(tenantId))
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsJsonAsync(new { error = "X-Tenant-Id header required" });
            return;
        }

        var tenantContext = new TenantContext
        {
            TenantId = tenantId,
            TenantTier = context.Request.Headers["X-Tenant-Tier"].FirstOrDefault() ?? "standard"
        };

        context.Items["TenantContext"] = tenantContext;
        logger.LogDebug("Tenant {TenantId} [{Tier}]", tenantId, tenantContext.TenantTier);

        await next(context);
    }
}
