namespace Inventory.Core.Models;

public class Order
{
    public int Id { get; private set; }
    public string CustomerName { get; private set; }
    public List<OrderItem> Items { get; private set; }
    public decimal TotalAmount { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public Order(int id, string customerName, List<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Müşteri adı boş olamaz.");
        if (items is null || items.Count == 0)
            throw new ArgumentException("Sipariş en az bir ürün içermelidir.");

        Id = id;
        CustomerName = customerName.Trim();
        Items = items;
        TotalAmount = items.Sum(i => i.LineTotal);
        CreatedAt = DateTime.UtcNow;
    }

    public Order(int id, string customerName, List<OrderItem> items, decimal totalAmount, DateTime createdAt)
    {
        Id = id;
        CustomerName = customerName;
        Items = items;
        TotalAmount = totalAmount;
        CreatedAt = createdAt;
    }
}