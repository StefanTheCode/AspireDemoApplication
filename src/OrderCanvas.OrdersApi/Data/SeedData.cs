using Microsoft.EntityFrameworkCore;

namespace OrderCanvas.OrdersApi.Data;

public static class SeedData
{
    public static async Task InitializeAsync(OrdersDbContext db)
    {
        await db.Database.EnsureCreatedAsync();
        // Orders are created by users through the API - no seed data needed.
        // The table is ready to accept new orders.
    }
}
