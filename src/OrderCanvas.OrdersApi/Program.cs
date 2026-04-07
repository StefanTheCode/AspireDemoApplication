// -----------------------------------------------------------------------
// OrderCanvas.OrdersApi - Program.cs
// -----------------------------------------------------------------------
// This is the Orders API - it creates, retrieves, and fulfills orders.
//
// KEY ASPIRE INTEGRATION POINTS:
//   1. AddServiceDefaults() - telemetry, health checks, service discovery
//   2. AddNpgsqlDbContext() - uses "ordersdb" connection injected by Aspire
//   3. MapDefaultEndpoints() - /health and /alive for the dashboard
//
// The Python fulfillment worker calls PUT /orders/{id}/fulfill to process orders.
// This cross-service interaction creates distributed traces you can see in the
// Aspire Dashboard - following the request from Python to .NET to PostgreSQL.
// -----------------------------------------------------------------------

using OrderCanvas.OrdersApi.Data;
using OrderCanvas.OrdersApi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// PostgreSQL via Aspire - "ordersdb" matches the database name in the AppHost
builder.AddNpgsqlDbContext<OrdersDbContext>("ordersdb");

// CORS: allow the frontend to call this API
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors();
app.MapDefaultEndpoints();
app.MapOrderEndpoints();

// Initialize database on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
    await SeedData.InitializeAsync(db);
}

app.Run();
