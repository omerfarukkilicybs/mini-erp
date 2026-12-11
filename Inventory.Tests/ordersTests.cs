using Inventory.Core.Models;

namespace Inventory.Tests;

public class OrderTests
{
    [Fact]
    public void NewOrder_CalculatesTotalAmountFromItems()
    {
        var items = new List<OrderItem>
        {
            new(1, "Klavye", 2, 1000m),
            new(2, "Mouse", 3, 500m)
        };

        var order = new Order(1, "Ahmet Yılmaz", items);

        Assert.Equal(3500m, order.TotalAmount);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public void NewOrder_EmptyCustomerOrItems_ThrowsArgumentException()
    {
        var items = new List<OrderItem> { new(1, "Klavye", 1, 1000m) };

        Assert.Throws<ArgumentException>(() => new Order(1, " ", items));
        Assert.Throws<ArgumentException>(() => new Order(1, "Ahmet", new List<OrderItem>()));
    }
}