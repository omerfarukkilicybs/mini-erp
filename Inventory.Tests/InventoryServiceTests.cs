using Inventory.Core.Models;
using Inventory.Core.Services;

namespace Inventory.Tests;

public class InventoryServiceTests
{
    [Fact]
    public void CreateProduct_withInitialStock_RecordsInitialInMovement()
    {
        var service = new InMemoryInventoryService();

        var product = service.CreateProduct("kb-01", "Mekanik Klavye", 10, 5, 1200m);
        
        var movements = service.GetMovements(product.Id);

        Assert.Single(movements);
        Assert.Equal(MovementType.In, movements[0].Type);
        Assert.Equal(10, movements[0].Quantity);
    }

    [Fact]
    public void CreateProduct_DubpilaceSku_ThrowsInvalidOperationException()
    {
        var service = new InMemoryInventoryService();
        service.CreateProduct("kb-01", "Klavye 1", 5, 2, 100m);

        Assert.Throws<InvalidOperationException>(() =>
            service.CreateProduct("KB-01", "Klavye 2", 3, 1, 200m));
    }
    [Fact]
    public void GetLowStockProducts_ReturnsOnlyProductsAtOrBelowMinimum()
    {
        var service = new InMemoryInventoryService();
        var p1 = service.CreateProduct("kb-01", "Klavye", 10, 5, 1200m);
        service.CreateProduct("ms-01", "Mouse", 20, 5, 450m);

        service.RecordMovement(p1.Id, MovementType.Out, 6, "Satis");
        var lowStock = service.GetLowStockProducts();

        Assert.Single(lowStock);
        Assert.Equal("KB-01", lowStock[0].Sku);
    }
}

