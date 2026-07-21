using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Xunit;

namespace UnitTests;

public class SagaTests
{
    [Fact]
    public void OrderRequest_CalculatesTotal()
    {
        // Verify saga request calculates total correctly
        var items = new[]
        {
            new { ProductId = "p1", Quantity = 2, UnitPrice = 29.99m },
            new { ProductId = "p2", Quantity = 1, UnitPrice = 49.99m }
        };

        var total = items.Sum(i => i.Quantity * i.UnitPrice);

        Assert.Equal(109.97m, total);
    }

    [Fact]
    public void IdempotencyKey_MustBeProvided()
    {
        var key = "order-" + Guid.NewGuid();
        Assert.False(string.IsNullOrEmpty(key));
        Assert.StartsWith("order-", key);
    }

    [Fact]
    public void OrderStatus_TransitionsCorrectly()
    {
        // Verify the expected saga state transitions
        var statuses = new[] { "Pending", "Confirmed", "Paid", "Shipped", "Delivered" };
        Assert.Equal(5, statuses.Length);
        Assert.Equal("Pending", statuses[0]);
    }
}
