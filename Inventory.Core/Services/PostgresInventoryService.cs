using Inventory.Core.Models;
using Npgsql;

namespace Inventory.Core.Services;

public class PostgresInventoryService : IInventoryService
{
    private readonly string _connectionString;

    public PostgresInventoryService(string connectionString)
    {
        _connectionString = connectionString;
        EnsureSchema();
    }

    private void EnsureSchema()
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand("""
            CREATE TABLE IF NOT EXISTS products (
                id SERIAL PRIMARY KEY,
                sku TEXT NOT NULL UNIQUE,
                name TEXT NOT NULL,
                stock_quantity INT NOT NULL CHECK (stock_quantity >= 0),
                min_stock_level INT NOT NULL CHECK (min_stock_level >= 0),
                unit_price NUMERIC(12, 2) NOT NULL CHECK (unit_price >= 0),
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS stock_movements (
                id SERIAL PRIMARY KEY,
                product_id INT NOT NULL REFERENCES products(id) ON DELETE CASCADE,
                type TEXT NOT NULL,
                quantity INT NOT NULL CHECK (quantity > 0),
                reason TEXT NOT NULL DEFAULT '-',
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS orders (
                id SERIAL PRIMARY KEY,
                customer_name TEXT NOT NULL,
                total_amount NUMERIC(12, 2) NOT NULL,
                created_at TIMESTAMPTZ NOT NULL DEFAULT NOW()
            );

            CREATE TABLE IF NOT EXISTS order_items (
                id SERIAL PRIMARY KEY,
                order_id INT NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
                product_id INT NOT NULL REFERENCES products(id),
                product_name TEXT NOT NULL,
                quantity INT NOT NULL CHECK (quantity > 0),
                unit_price NUMERIC(12, 2) NOT NULL
            );
            """, conn);
        cmd.ExecuteNonQuery();
    }

    public Product CreateProduct(string sku, string name, int initialStock, int minStockLevel, decimal unitPrice)
    {
        var temp = new Product(0, sku, name, initialStock, minStockLevel, unitPrice);

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        try
        {
            using var cmd = new NpgsqlCommand("""
                INSERT INTO products (sku, name, stock_quantity, min_stock_level, unit_price)
                VALUES (@sku, @name, @stock, @min, @price)
                RETURNING id, sku, name, stock_quantity, min_stock_level, unit_price, created_at;
                """, conn, tx);
            cmd.Parameters.AddWithValue("sku", temp.Sku);
            cmd.Parameters.AddWithValue("name", temp.Name);
            cmd.Parameters.AddWithValue("stock", temp.StockQuantity);
            cmd.Parameters.AddWithValue("min", temp.MinStockLevel);
            cmd.Parameters.AddWithValue("price", temp.UnitPrice);

            Product created;
            using (var r = cmd.ExecuteReader())
            {
                r.Read();
                created = ReadProduct(r);
            }

            if (initialStock > 0)
            {
                using var mvCmd = new NpgsqlCommand("""
                    INSERT INTO stock_movements (product_id, type, quantity, reason)
                    VALUES (@pid, @type, @qty, @reason);
                    """, conn, tx);
                mvCmd.Parameters.AddWithValue("pid", created.Id);
                mvCmd.Parameters.AddWithValue("type", MovementType.In.ToString());
                mvCmd.Parameters.AddWithValue("qty", initialStock);
                mvCmd.Parameters.AddWithValue("reason", "Initial stock");
                mvCmd.ExecuteNonQuery();
            }

            tx.Commit();
            return created;
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            throw new InvalidOperationException($"'{temp.Sku}' SKU kodu zaten kayıtlı.");
        }
    }

    public List<Product> GetAllProducts()
    {
        var list = new List<Product>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, sku, name, stock_quantity, min_stock_level, unit_price, created_at FROM products ORDER BY id;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(ReadProduct(r));
        return list;
    }

    public List<Product> GetLowStockProducts()
    {
        var list = new List<Product>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, sku, name, stock_quantity, min_stock_level, unit_price, created_at FROM products WHERE stock_quantity <= min_stock_level ORDER BY id;", conn);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(ReadProduct(r));
        return list;
    }

    public Product? GetProductById(int id)
    {
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, sku, name, stock_quantity, min_stock_level, unit_price, created_at FROM products WHERE id = @id;", conn);
        cmd.Parameters.AddWithValue("id", id);
        using var r = cmd.ExecuteReader();
        return r.Read() ? ReadProduct(r) : null;
    }

    public StockMovement RecordMovement(int productId, MovementType type, int quantity, string reason)
    {
        var cleanReason = string.IsNullOrWhiteSpace(reason) ? "-" : reason.Trim();

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        Product product;
        using (var getCmd = new NpgsqlCommand(
            "SELECT id, sku, name, stock_quantity, min_stock_level, unit_price, created_at FROM products WHERE id = @id FOR UPDATE;", conn, tx))
        {
            getCmd.Parameters.AddWithValue("id", productId);
            using var r = getCmd.ExecuteReader();
            if (!r.Read())
                throw new KeyNotFoundException($"#{productId} numaralı ürün bulunamadı.");
            product = ReadProduct(r);
        }

        product.ApplyMovement(type, quantity);

        using (var updCmd = new NpgsqlCommand(
            "UPDATE products SET stock_quantity = @stock WHERE id = @id;", conn, tx))
        {
            updCmd.Parameters.AddWithValue("stock", product.StockQuantity);
            updCmd.Parameters.AddWithValue("id", productId);
            updCmd.ExecuteNonQuery();
        }

        StockMovement movement;
        using (var mvCmd = new NpgsqlCommand("""
            INSERT INTO stock_movements (product_id, type, quantity, reason)
            VALUES (@pid, @type, @qty, @reason)
            RETURNING id, product_id, type, quantity, reason, created_at;
            """, conn, tx))
        {
            mvCmd.Parameters.AddWithValue("pid", productId);
            mvCmd.Parameters.AddWithValue("type", type.ToString());
            mvCmd.Parameters.AddWithValue("qty", quantity);
            mvCmd.Parameters.AddWithValue("reason", cleanReason);

            using var r = mvCmd.ExecuteReader();
            r.Read();
            movement = ReadMovement(r);
        }

        tx.Commit();
        return movement;
    }

    public List<StockMovement> GetMovements(int productId)
    {
        if (GetProductById(productId) is null)
            throw new KeyNotFoundException($"#{productId} numaralı ürün bulunamadı.");

        var list = new List<StockMovement>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(
            "SELECT id, product_id, type, quantity, reason, created_at FROM stock_movements WHERE product_id = @pid ORDER BY id;", conn);
        cmd.Parameters.AddWithValue("pid", productId);
        using var r = cmd.ExecuteReader();
        while (r.Read())
            list.Add(ReadMovement(r));
        return list;
    }

    public Order CreateOrder(string customerName, List<OrderLineInput> items)
    {
        if (string.IsNullOrWhiteSpace(customerName))
            throw new ArgumentException("Müşteri adı boş olamaz.");
        if (items is null || items.Count == 0)
            throw new ArgumentException("Sipariş en az bir ürün içermelidir.");

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var tx = conn.BeginTransaction();

        var orderItems = new List<OrderItem>();
        foreach (var line in items)
        {
            if (line.Quantity <= 0)
                throw new ArgumentException("Sipariş adedi 0'dan büyük olmalıdır.");

            Product product;
            using (var getCmd = new NpgsqlCommand(
                "SELECT id, sku, name, stock_quantity, min_stock_level, unit_price, created_at FROM products WHERE id = @id FOR UPDATE;", conn, tx))
            {
                getCmd.Parameters.AddWithValue("id", line.ProductId);
                using var r = getCmd.ExecuteReader();
                if (!r.Read())
                    throw new KeyNotFoundException($"#{line.ProductId} numaralı ürün bulunamadı.");
                product = ReadProduct(r);
            }

            product.ApplyMovement(MovementType.Out, line.Quantity);

            using (var updCmd = new NpgsqlCommand(
                "UPDATE products SET stock_quantity = @stock WHERE id = @id;", conn, tx))
            {
                updCmd.Parameters.AddWithValue("stock", product.StockQuantity);
                updCmd.Parameters.AddWithValue("id", product.Id);
                updCmd.ExecuteNonQuery();
            }

            orderItems.Add(new OrderItem(product.Id, product.Name, line.Quantity, product.UnitPrice));
        }

        var total = orderItems.Sum(i => i.LineTotal);
        int orderId;
        DateTime createdAt;
        using (var ordCmd = new NpgsqlCommand("""
            INSERT INTO orders (customer_name, total_amount)
            VALUES (@customer, @total)
            RETURNING id, created_at;
            """, conn, tx))
        {
            ordCmd.Parameters.AddWithValue("customer", customerName.Trim());
            ordCmd.Parameters.AddWithValue("total", total);
            using var r = ordCmd.ExecuteReader();
            r.Read();
            orderId = r.GetInt32(0);
            createdAt = r.GetDateTime(1);
        }

        foreach (var item in orderItems)
        {
            using var itemCmd = new NpgsqlCommand("""
                INSERT INTO order_items (order_id, product_id, product_name, quantity, unit_price)
                VALUES (@oid, @pid, @pname, @qty, @price);
                """, conn, tx);
            itemCmd.Parameters.AddWithValue("oid", orderId);
            itemCmd.Parameters.AddWithValue("pid", item.ProductId);
            itemCmd.Parameters.AddWithValue("pname", item.ProductName);
            itemCmd.Parameters.AddWithValue("qty", item.Quantity);
            itemCmd.Parameters.AddWithValue("price", item.UnitPrice);
            itemCmd.ExecuteNonQuery();

            using var mvCmd = new NpgsqlCommand("""
                INSERT INTO stock_movements (product_id, type, quantity, reason)
                VALUES (@pid, @type, @qty, @reason);
                """, conn, tx);
            mvCmd.Parameters.AddWithValue("pid", item.ProductId);
            mvCmd.Parameters.AddWithValue("type", MovementType.Out.ToString());
            mvCmd.Parameters.AddWithValue("qty", item.Quantity);
            mvCmd.Parameters.AddWithValue("reason", $"Order #{orderId}");
            mvCmd.ExecuteNonQuery();
        }

        tx.Commit();
        return new Order(orderId, customerName.Trim(), orderItems, total, createdAt);
    }

    public List<Order> GetAllOrders()
    {
        var orders = new List<Order>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();

        using var cmd = new NpgsqlCommand(
            "SELECT id, customer_name, total_amount, created_at FROM orders ORDER BY id DESC;", conn);
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
                orders.Add(new Order(r.GetInt32(0), r.GetString(1), new List<OrderItem>(), r.GetDecimal(2), r.GetDateTime(3)));
        }

        foreach (var order in orders)
        {
            using var itemCmd = new NpgsqlCommand(
                "SELECT product_id, product_name, quantity, unit_price FROM order_items WHERE order_id = @oid ORDER BY id;", conn);
            itemCmd.Parameters.AddWithValue("oid", order.Id);
            using var ir = itemCmd.ExecuteReader();
            while (ir.Read())
                order.Items.Add(new OrderItem(ir.GetInt32(0), ir.GetString(1), ir.GetInt32(2), ir.GetDecimal(3)));
        }

        return orders;
    }

    private static Product ReadProduct(NpgsqlDataReader r) => new(
        id: r.GetInt32(0),
        sku: r.GetString(1),
        name: r.GetString(2),
        stockQuantity: r.GetInt32(3),
        minStockLevel: r.GetInt32(4),
        unitPrice: r.GetDecimal(5),
        createdAt: r.GetDateTime(6)
    );

    private static StockMovement ReadMovement(NpgsqlDataReader r) => new(
        id: r.GetInt32(0),
        productId: r.GetInt32(1),
        type: Enum.Parse<MovementType>(r.GetString(2)),
        quantity: r.GetInt32(3),
        reason: r.GetString(4),
        createdAt: r.GetDateTime(5)
    );
}