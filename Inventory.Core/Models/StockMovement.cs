namespace Inventory.Core.Models;

public class StockMovement
{
    public int Id { get; private set; }
    public int ProductId { get; private set; }
    public MovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public string Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

        public StockMovement(int id, int productId, MovementType type, int quantity, string reason)
    {
        if (quantity <= 0)
            throw new ArgumentException("Miktar 0'dan büyük olmalıdır.");

        Id = id;
        ProductId = productId;
        Type = type;
        Quantity = quantity;
        Reason = string.IsNullOrWhiteSpace(reason) ? "-" : reason.Trim();
        CreatedAt = DateTime.UtcNow;
    }

    public StockMovement(int id, int productId, MovementType type, int quantity, string reason, DateTime createdAt)
    {
        Id = id;
        ProductId = productId;
        Type = type;
        Quantity = quantity;
        Reason = reason;
        CreatedAt = createdAt;
    }
}