using Inventory.Core.Models;

namespace Inventory.Core.Models;

public interface IInventoryService
{
    Product CreateProduct(string sku, string name, int initialStock, int minStockLevel, decimal unitPrice);
    List<Product> GetAllProducts();
    List<Product> GetLowStockProducts();
    Product? GetProductById(int id);
    StockMovement RecordMovement(int productId, MovementType type, int quantity, string reason);
    List<StockMovement> GetMovements(int productId);
}