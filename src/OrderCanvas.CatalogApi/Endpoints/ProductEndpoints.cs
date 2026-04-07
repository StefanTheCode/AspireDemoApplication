using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using OrderCanvas.CatalogApi.Data;
using OrderCanvas.CatalogApi.Models;

namespace OrderCanvas.CatalogApi.Endpoints;

/// <summary>
/// Product endpoints for the Catalog API.
/// Demonstrates cache-aside pattern with Redis and PostgreSQL.
///
/// HOW ASPIRE HELPS HERE:
///   - The Redis and PostgreSQL connections are injected automatically by Aspire.
///   - No connection strings in appsettings.json - Aspire wires them from the AppHost.
///   - Every HTTP call is automatically traced via OpenTelemetry (from ServiceDefaults).
///   - Cache hits/misses appear as structured logs in the Aspire Dashboard.
/// </summary>
public static class ProductEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public static void MapProductEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/products")
            .WithTags("Products");

        // GET /products - returns all products, cached in Redis for 30 seconds
        group.MapGet("/", async (
            CatalogDbContext db,
            IDistributedCache cache,
            ILogger<Program> logger) =>
        {
            const string cacheKey = "products:all";

            // Try Redis cache first
            var cached = await cache.GetStringAsync(cacheKey);
            if (cached is not null)
            {
                logger.LogInformation("Cache HIT for {CacheKey}", cacheKey);
                var cachedProducts = JsonSerializer.Deserialize<List<Product>>(cached, JsonOptions);
                return Results.Ok(cachedProducts);
            }

            // Cache miss - query PostgreSQL
            logger.LogInformation("Cache MISS for {CacheKey} - querying database", cacheKey);
            var products = await db.Products
                .AsNoTracking()
                .OrderBy(p => p.Name)
                .ToListAsync();

            // Store in Redis with 30-second expiration
            await cache.SetStringAsync(cacheKey,
                JsonSerializer.Serialize(products, JsonOptions),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                });

            return Results.Ok(products);
        })
        .WithName("GetProducts")
        .WithSummary("Get all products")
        .Produces<List<Product>>();

        // GET /products/{id} - returns a single product, cached individually
        group.MapGet("/{id:int}", async (
            int id,
            CatalogDbContext db,
            IDistributedCache cache,
            ILogger<Program> logger) =>
        {
            var cacheKey = $"products:{id}";

            var cached = await cache.GetStringAsync(cacheKey);
            if (cached is not null)
            {
                logger.LogInformation("Cache HIT for {CacheKey}", cacheKey);
                var cachedProduct = JsonSerializer.Deserialize<Product>(cached, JsonOptions);
                return Results.Ok(cachedProduct);
            }

            logger.LogInformation("Cache MISS for {CacheKey} - querying database", cacheKey);
            var product = await db.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product is null)
                return Results.NotFound();

            await cache.SetStringAsync(cacheKey,
                JsonSerializer.Serialize(product, JsonOptions),
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                });

            return Results.Ok(product);
        })
        .WithName("GetProductById")
        .WithSummary("Get a product by ID")
        .Produces<Product>()
        .Produces(404);
    }
}
