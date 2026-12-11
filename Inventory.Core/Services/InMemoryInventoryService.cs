using Inventory.Core.Models;

namespace Inventory.Core.Services;

public class InMemoryInventoryService : IInventoryService
{
    private readonly List<Product> _products = new();
    private readonly List<StockMovement> _movements = new();
    private int _nextProductId = 1;
    private int _nextMovementId = 1;
    private readonly List<Order> _orders = new();
    private int _nextOrderId = 1;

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
    
    public Order CreateOrder(string customerName, List<OrderLineInput> items)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Müşteri adı boş olamaz.");
        if (items is null || items.Count == 0)
            throw new ArgumentException("Sipariş en az bir ürün içermelidir.");

        var resolved = new List<(Product product, int qty)>();
        foreach (var line in items)
        {
            if (line.Quantity <= 0)
                throw new ArgumentException("Sipariş adedi 0'dan büyük olmalıdır.");

            var product = GetProductById(line.ProductId)
                ?? throw new KeyNotFoundException($"#{line.ProductId} numaralı ürün bulunamadı.");

            if (product.StockQuantity < line.Quantity)
                throw new InvalidOperationException($"Yetersiz stok ({product.Name}). Mevcut: {product.StockQuantity}, istenen: {line.Quantity}.");

            resolved.Add((product, line.Quantity));
        }

        var orderId = _nextOrderId++;
        var orderItems = new List<OrderItem>();
        foreach (var (product, qty) in resolved)
        {
            product.ApplyMovement(MovementType.Out, qty);
            _movements.Add(new StockMovement(_nextMovementId++, product.Id, MovementType.Out, qty, $"Order #{orderId}"));
            orderItems.Add(new OrderItem(product.Id, product.Name, qty, product.UnitPrice));
        }

        var order = new Order(orderId, customerName, orderItems);
        _orders.Add(order);
        return order;
    }

    public List<Order> GetAllOrders() => new(_orders);
}