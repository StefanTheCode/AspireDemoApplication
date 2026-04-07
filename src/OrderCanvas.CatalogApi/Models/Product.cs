namespace OrderCanvas.CatalogApi.Models;

/// <summary>
/// Represents a product in the catalog.
/// This is the core entity stored in PostgreSQL and cached in Redis.
/// </summary>
public class Product
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    public decimal Price { get; set; }
    public required string Category { get; set; }
    public required string ImageUrl { get; set; }
    public int StockQuantity { get; set; }
}
