using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using OrderService.Saga;
using SharedKernel.Caching;
using SharedKernel.MultiTenancy;

namespace OrderService.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/orders")
            .WithTags("Orders")
            .WithOpenApi();

        // POST /api/v1/orders — Idempotency-Key required
        group.MapPost("/", CreateOrder)
            .WithName("CreateOrder")
            .Produces<OrderResponse>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status409Conflict);

        // GET /api/v1/orders/{id}
        group.MapGet("/{id:guid}", GetOrder)
            .WithName("GetOrder")
            .Produces<OrderResponse>()
            .Produces(StatusCodes.Status404NotFound);

        // GET /api/v1/orders
        group.MapGet("/", ListOrders)
            .WithName("ListOrders")
            .Produces<List<OrderResponse>>();

        // Health check
        app.MapGet("/healthz", () => Results.Ok(new { status = "healthy", timestamp = DateTimeOffset.UtcNow }))
            .WithTags("Health")
            .ExcludeFromDescription();
    }

    private static async Task<IResult> CreateOrder(
        HttpRequest request,
        PlaceOrderSaga saga,
        HttpContext context)
    {
        var idempotencyKey = request.Headers["Idempotency-Key"].FirstOrDefault();
        if (string.IsNullOrEmpty(idempotencyKey))
            return Results.BadRequest(new { error = "Idempotency-Key header required" });

        var tenant = context.Items["TenantContext"] as TenantContext;
        if (tenant is null)
            return Results.BadRequest(new { error = "Tenant context missing" });

        var body = await request.ReadFromJsonAsync<CreateOrderRequest>();
        if (body is null)
            return Results.BadRequest(new { error = "Invalid request body" });

        var result = await saga.ExecuteAsync(new OrderRequest(
            body.CustomerId,
            tenant.TenantId,
            body.Items.Select(i => new OrderItemRequest(i.ProductId, i.ProductName, i.Quantity, i.UnitPrice)).ToList(),
            idempotencyKey
        ));

        if (!result.Success)
            return Results.Conflict(new { error = result.Error });

        return Results.Created($"/api/v1/orders/{result.OrderId}", new OrderResponse(result.OrderId!.Value));
    }

    private static async Task<IResult> GetOrder(
        Guid id,
        OrderDbContext db,
        CacheAside cache)
    {
        var order = await cache.GetOrSetAsync(
            $"order:{id}",
            async () => await db.Orders
                .Include(o => o.Items)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id),
            TimeSpan.FromMinutes(10));

        return order is null
            ? Results.NotFound()
            : Results.Ok(OrderResponse.From(order));
    }

    private static async Task<IResult> ListOrders(
        OrderDbContext db,
        int page = 1,
        int pageSize = 20)
    {
        var orders = await db.Orders
            .AsNoTracking()
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Results.Ok(orders.Select(OrderResponse.From));
    }
}

public record CreateOrderRequest(string CustomerId, List<CreateOrderItemRequest> Items);
public record CreateOrderItemRequest(string ProductId, string ProductName, int Quantity, decimal UnitPrice);
public record OrderResponse(Guid OrderId, string? Status = null, decimal? Total = null)
{
    public static OrderResponse From(Order order) =>
        new(order.Id, order.Status.ToString(), order.Total);
}
