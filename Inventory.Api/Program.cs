using System.Text.Json.Serialization;
using Inventory.Core.Models;
using Inventory.Core.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var connString = Environment.GetEnvironmentVariable("DATABASE_URL");
if (!string.IsNullOrWhiteSpace(connString))
    builder.Services.AddSingleton<IInventoryService>(new
PostgresInventoryService(connString));
else
    builder.Services.AddSingleton<IInventoryService,
InMemoryInventoryService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health", () => Results.Ok(new {status = "ok"}));

app.MapGet("/api/products", (IInventoryService service) =>
    Results.Ok(service.GetAllProducts()));

app.MapGet("/api/products/low-stock", (IInventoryService service) =>
    Results.Ok(service.GetLowStockProducts()));

app.MapGet("/api/products/{id:int}", (int id, IInventoryService service) =>
{
    var product = service.GetProductById(id);
    return product is null
        ? Results.NotFound(new { error = $"#{id} numaralı ürün bulunamadı." })
        : Results.Ok(product);
});

app.MapPost("/api/products", (CreateProductRequest req, IInventoryService service) =>
{
    try
    {
        var created = service.CreateProduct(req.Sku, req.Name, req.InitialStock, req.MinStockLevel, req.UnitPrice);
        return Results.Created($"/api/products/{created.Id}", created);
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.Conflict(new { error = ex.Message });
    }
});

app.MapPost("/api/products/{id:int}/movements", (int id, RecordMovementRequest req, IInventoryService service) =>
{
    try
    {
        var movement = service.RecordMovement(id, req.Type, req.Quantity, req.Reason);
            return Results.Created($"/api/products/{id}/movements", movement);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapGet("/api/products/{id:int}/movements", (int id, IInventoryService service) =>
{
    try
    {
        return Results.Ok(service.GetMovements(id));
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
});

app.MapGet("/api/orders", (IInventoryService service) =>
    Results.Ok(service.GetAllOrders()));

app.MapPost("/api/orders", (CreateOrderRequest req, IInventoryService service) =>
{
    try
    {
        var order = service.CreateOrder(req.CustomerName, req.Items);
        return Results.Created($"/api/orders/{order.Id}", order);
    }
    catch (KeyNotFoundException ex)
    {
        return Results.NotFound(new { error = ex.Message });
    }
    catch (ArgumentException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
    catch (InvalidOperationException ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
}); 

app.Run();

record CreateProductRequest(string Sku, string Name, int InitialStock, int MinStockLevel, decimal UnitPrice);
record RecordMovementRequest(MovementType Type, int Quantity, string Reason);
record CreateOrderRequest(string CustomerName, List<OrderLineInput> Items);