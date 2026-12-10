using Inventory.Core.Models;

namespace Inventory.Tests;

public class ProductTests
{
    [Fact]
    public void ApplyMovement_InAndOut_UpdatesStockAndLowStockFlag()
    {
        var product = new Product(1, "kb-01", "Mekanik Klavye", initialStock: 10, minStockLevel: 5, unitPrice: 1200m);

            product.ApplyMovement(MovementType.Out, 6);
            Assert.Equal(4, product.StockQuantity);
            Assert.True(product.IsLowStock);

            product.ApplyMovement(MovementType.In, 5);
            Assert.Equal(9, product.StockQuantity);
            Assert.False(product.IsLowStock);
    }

    [Fact]
    public void 
ApplyMovement_OutMoreThanStock_ThrowsInvalidOperationException()
    {
        var product = new Product(1, "ms-01", "Kablosuz Mouse", initialStock: 3, minStockLevel: 2, unitPrice: 450m);

            Assert.Throws<InvalidOperationException>(() =>
                product.ApplyMovement(MovementType.Out, 5));
    }

    [Fact]
    public void NewProduct_EmptySku_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new Product(1, " ", "Monitör", 5, 2, 5000m));
    }
}