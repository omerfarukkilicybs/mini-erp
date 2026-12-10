using Inventory.Core.Models;

namespace Inventory.Core.Services;

public class InMemoryInventoryService : IInventoryService
{
    private readonly List<Product> _products = new();
    private readonly List<StockMovement> _movements = new();
    private int _nextProductId = 1;
    private int _nextMovementId = 1;

    public Product CreateProduct(string sku, string name, int initialStock, int minStockLevel, decimal unitPrice)
    {
        var normalizedSku = sku.Trim().ToUpperInvariant();
        if (_products.Any(p => p.Sku == normalizedSku))
            throw new InvalidOperationException($"'{normalizedSku}' SKU kodu zaten kayıtlı.");

        var product = new Product(_nextProductId++, sku, name, initialStock, minStockLevel, unitPrice);
            _products.Add(product);

            if (initialStock > 0)
            {
                _movements.Add(new StockMovement(_nextMovementId++, product.Id, MovementType.In, initialStock, "Initial stock"));
            }

            return product;
    } 

    public List<Product> GetAllProducts() => new(_products);

    public List<Product> GetLowStockProducts() =>
        _products.Where(p => p.IsLowStock).ToList();

    public Product? GetProductById(int id) =>
        _products.FirstOrDefault(p => p.Id == id);

    public StockMovement RecordMovement(int productId, MovementType type, int quantity, string reason)
    {
        var product = GetProductById(productId)
            ?? throw new KeyNotFoundException($"#{productId} numaralı ürün bulunamadı.");

        product.ApplyMovement(type, quantity);

        var movement = new StockMovement(_nextMovementId++, productId, type, quantity, reason);
            _movements.Add(movement);
            return movement;
    }

    public List<StockMovement> GetMovements(int productId)
    {
        if (GetProductById(productId) is null)
            throw new KeyNotFoundException($"#{productId} numaralı ürün bulunamadı.");

        return _movements.Where(m => m.ProductId == productId).ToList();
    }
}