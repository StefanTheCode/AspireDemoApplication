using Microsoft.EntityFrameworkCore;
using OrderCanvas.OrdersApi.Data;
using OrderCanvas.OrdersApi.Models;

namespace OrderCanvas.OrdersApi.Endpoints;

/// <summary>
/// Order endpoints for the Orders API.
///
/// HOW ASPIRE HELPS HERE:
///   - PostgreSQL connection is injected by Aspire - no manual connection string.
///   - Every HTTP call appears as a distributed trace in the Aspire Dashboard.
///   - The Python fulfillment worker calls these endpoints, creating cross-service traces
///     that you can follow in the dashboard from Python → .NET → PostgreSQL.
/// </summary>
public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/orders")
            .WithTags("Orders");

        // POST /orders - create a new order
        group.MapPost("/", async (
            CreateOrderRequest request,
            OrdersDbContext db,
            ILogger<Program> logger) =>
        {
            var order = new Order
            {
                CustomerName = request.CustomerName,
                CustomerEmail = request.CustomerEmail,
                CreatedAt = DateTime.UtcNow,
                Status = "Pending",
                Items = request.Items.Select(i => new OrderItem
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity
                }).ToList()
            };
            order.TotalAmount = order.Items.Sum(i => i.UnitPrice * i.Quantity);

            db.Orders.Add(order);
            await db.SaveChangesAsync();

            logger.LogInformation(
                "Order {OrderId} created for {Customer} with {ItemCount} items, total ${Total}",
                order.Id, order.CustomerName, order.Items.Count, order.TotalAmount);

            return Results.Created($"/orders/{order.Id}", order);
        })
        .WithName("CreateOrder")
        .WithSummary("Create a new order")
        .Produces<Order>(201);

        // GET /orders/{id} - get a single order with its items
        group.MapGet("/{id:int}", async (
            int id,
            OrdersDbContext db) =>
        {
            var order = await db.Orders
                .Include(o => o.Items)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.Id == id);

            return order is null ? Results.NotFound() : Results.Ok(order);
        })
        .WithName("GetOrderById")
        .WithSummary("Get an order by ID")
        .Produces<Order>()
        .Produces(404);

        // GET /orders - list all orders (with optional status filter)
        group.MapGet("/", async (
            string? status,
            OrdersDbContext db) =>
        {
            var query = db.Orders
                .Include(o => o.Items)
                .AsNoTracking()
                .OrderByDescending(o => o.CreatedAt)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(o => o.Status == status);
            }

            var orders = await query.ToListAsync();
            return Results.Ok(orders);
        })
        .WithName("GetOrders")
        .WithSummary("Get all orders, optionally filtered by status")
        .Produces<List<Order>>();

        // PUT /orders/{id}/fulfill - mark an order as fulfilled
        // This endpoint is called by the Python fulfillment worker.
        group.MapPut("/{id:int}/fulfill", async (
            int id,
            OrdersDbContext db,
            ILogger<Program> logger) =>
        {
            var order = await db.Orders.FindAsync(id);
            if (order is null)
                return Results.NotFound();

            if (order.Status == "Fulfilled")
                return Results.Ok(order);

            order.Status = "Fulfilled";
            order.FulfilledAt = DateTime.UtcNow;
            await db.SaveChangesAsync();

            logger.LogInformation(
                "Order {OrderId} fulfilled for {Customer}",
                order.Id, order.CustomerName);

            return Results.Ok(order);
        })
        .WithName("FulfillOrder")
        .WithSummary("Mark an order as fulfilled (called by the fulfillment worker)")
        .Produces<Order>()
        .Produces(404);
    }
}

// -----------------------------------------------------------------------
// Request DTOs
// -----------------------------------------------------------------------

public record CreateOrderRequest(
    string CustomerName,
    string CustomerEmail,
    List<CreateOrderItemRequest> Items);

public record CreateOrderItemRequest(
    int ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity);
