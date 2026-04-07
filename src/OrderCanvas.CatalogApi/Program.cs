// -----------------------------------------------------------------------
// OrderCanvas.CatalogApi - Program.cs
// -----------------------------------------------------------------------
// This is the Catalog API - it serves product data.
//
// KEY ASPIRE INTEGRATION POINTS:
//   1. AddServiceDefaults() - configures OpenTelemetry, health checks, service discovery
//   2. AddNpgsqlDbContext() - uses the connection string Aspire injected (named "catalogdb")
//   3. AddRedisDistributedCache() - uses the Redis connection Aspire injected (named "redis")
//   4. MapDefaultEndpoints() - registers /health and /alive endpoints
//
// WHAT WOULD BE HARDER WITHOUT ASPIRE:
//   - You'd need to manually configure the PostgreSQL connection string in appsettings.json
//   - You'd need to manually configure the Redis connection string
//   - You'd need to install and configure OpenTelemetry packages yourself
//   - You'd need to set up health checks manually
//   - None of it would show up in a unified dashboard
// -----------------------------------------------------------------------

using OrderCanvas.CatalogApi.Data;
using OrderCanvas.CatalogApi.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Aspire service defaults: telemetry, health checks, service discovery, resilience
builder.AddServiceDefaults();

// PostgreSQL via Aspire - the connection name "catalogdb" matches what the AppHost defined.
// Aspire automatically injects the correct connection string as an environment variable.
builder.AddNpgsqlDbContext<CatalogDbContext>("catalogdb");

// Redis via Aspire - the connection name "redis" matches the AppHost resource name.
// This registers IDistributedCache backed by the Aspire-managed Redis container.
builder.AddRedisDistributedCache("redis");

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

// Map Aspire health check endpoints (/health, /alive)
app.MapDefaultEndpoints();

// Map product API endpoints
app.MapProductEndpoints();

// Initialize database and seed with sample products on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    await SeedData.InitializeAsync(db);
}

app.Run();
