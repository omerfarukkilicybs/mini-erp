namespace Inventory.Core.Models;

public class Product
{
    public int Id { get; private set; }
    public string Sku { get; private set; }
    public string Name { get; private set; }
    public int StockQuantity { get; private set; }
    public int MinStockLevel { get; private set; }
    public decimal UnitPrice { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public bool IsLowStock => StockQuantity <= MinStockLevel;

        public Product(int id, string sku, string name, int initialStock, int minStockLevel, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU boş olamaz.");
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Ürün adı boş olamaz.");
        if (initialStock < 0)
            throw new ArgumentException("Başlangıç stoğu negatif olamaz.");
        if (minStockLevel < 0)
            throw new ArgumentException("Kritik stok seviyesi negatif olamaz.");
        if (unitPrice < 0)
            throw new ArgumentException("Birim fiyat negatif olamaz.");

        Id = id;
        Sku = sku.Trim().ToUpperInvariant();
        Name = name.Trim();
        StockQuantity = initialStock;
        MinStockLevel = minStockLevel;
        UnitPrice = unitPrice;
        CreatedAt = DateTime.UtcNow;
    }

    public Product(int id, string sku, string name, int stockQuantity, int minStockLevel, decimal unitPrice, DateTime createdAt)
    {
        Id = id;
        Sku = sku;
        Name = name;
        StockQuantity = stockQuantity;
        MinStockLevel = minStockLevel;
        UnitPrice = unitPrice;
        CreatedAt = createdAt;
    }

    public void ApplyMovement(MovementType type, int quantity)
    {
        if(quantity <= 0)
            throw new InvalidOperationException("Miktar 0'dan büyük olmalıdır.");
        
        if (type == MovementType.Out && StockQuantity < quantity)
            throw new InvalidOperationException($"Yetersiz stok. Mevcut: {StockQuantity}, istenen: {quantity}.");

        StockQuantity = type == MovementType.In
            ? StockQuantity + quantity
            : StockQuantity - quantity;
    }
}