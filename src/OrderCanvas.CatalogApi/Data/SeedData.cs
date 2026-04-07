using Microsoft.EntityFrameworkCore;
using OrderCanvas.CatalogApi.Models;

namespace OrderCanvas.CatalogApi.Data;

/// <summary>
/// Seeds the catalog database with sample products.
/// In production, you'd use EF Core migrations instead of EnsureCreated.
/// For this learning demo, we keep it simple.
/// </summary>
public static class SeedData
{
    public static async Task InitializeAsync(CatalogDbContext db)
    {
        // Create tables if they don't exist (simple approach for demos)
        await db.Database.EnsureCreatedAsync();

        // Only seed if the table is empty
        if (await db.Products.AnyAsync())
            return;

        var products = new List<Product>
        {
            new()
            {
                Name = "Mechanical Keyboard",
                Description = "Premium mechanical keyboard with Cherry MX Blue switches and RGB backlighting. Perfect for developers who love tactile feedback.",
                Price = 129.99m,
                Category = "Electronics",
                ImageUrl = "https://placehold.co/400x300/2563eb/white?text=Keyboard",
                StockQuantity = 45
            },
            new()
            {
                Name = "Ultra-Wide Monitor",
                Description = "34-inch curved ultra-wide monitor with 3440x1440 resolution. Great for coding with multiple panels side by side.",
                Price = 549.99m,
                Category = "Electronics",
                ImageUrl = "https://placehold.co/400x300/7c3aed/white?text=Monitor",
                StockQuantity = 12
            },
            new()
            {
                Name = "Standing Desk",
                Description = "Electric sit-stand desk with memory presets. Smooth height adjustment from 28 to 48 inches.",
                Price = 399.99m,
                Category = "Furniture",
                ImageUrl = "https://placehold.co/400x300/059669/white?text=Desk",
                StockQuantity = 8
            },
            new()
            {
                Name = "Noise-Canceling Headphones",
                Description = "Wireless over-ear headphones with active noise cancellation. 30-hour battery life.",
                Price = 249.99m,
                Category = "Electronics",
                ImageUrl = "https://placehold.co/400x300/dc2626/white?text=Headphones",
                StockQuantity = 30
            },
            new()
            {
                Name = "Ergonomic Mouse",
                Description = "Vertical ergonomic mouse designed to reduce wrist strain during long coding sessions.",
                Price = 69.99m,
                Category = "Electronics",
                ImageUrl = "https://placehold.co/400x300/d97706/white?text=Mouse",
                StockQuantity = 60
            },
            new()
            {
                Name = "Developer Backpack",
                Description = "Water-resistant laptop backpack with padded compartment for up to 17-inch laptops. Includes USB charging port.",
                Price = 79.99m,
                Category = "Accessories",
                ImageUrl = "https://placehold.co/400x300/4f46e5/white?text=Backpack",
                StockQuantity = 25
            },
            new()
            {
                Name = "USB-C Hub",
                Description = "7-in-1 USB-C hub with HDMI, USB 3.0, SD card reader, and ethernet. Essential for modern laptops.",
                Price = 49.99m,
                Category = "Accessories",
                ImageUrl = "https://placehold.co/400x300/0891b2/white?text=USB-C+Hub",
                StockQuantity = 100
            },
            new()
            {
                Name = "Desk Lamp",
                Description = "LED desk lamp with adjustable color temperature and brightness. Eye-care technology for late-night coding.",
                Price = 39.99m,
                Category = "Furniture",
                ImageUrl = "https://placehold.co/400x300/ca8a04/white?text=Lamp",
                StockQuantity = 50
            }
        };

        db.Products.AddRange(products);
        await db.SaveChangesAsync();
    }
}
