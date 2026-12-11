using Inventory.Core.Models;

namespace Inventory.Core.Services;

public record OrderLineInput(int ProductId, int Quantity);

public interface IInventoryService
{
    Product CreateProduct(string sku, string name, int initialStock, int minStockLevel, decimal unitPrice);
    List<Product> GetAllProducts();
    List<Product> GetLowStockProducts();
    Product? GetProductById(int id);
    StockMovement RecordMovement(int productId, MovementType type, int quantity, string reason);
    List<StockMovement> GetMovements(int productId);
    Order CreateOrder(string customerName, List<OrderLineInput> items);
    List<Order> GetAllOrders();
}