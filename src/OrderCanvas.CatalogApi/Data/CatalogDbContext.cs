using Microsoft.EntityFrameworkCore;
using OrderCanvas.CatalogApi.Models;

namespace OrderCanvas.CatalogApi.Data;

public class CatalogDbContext(DbContextOptions<CatalogDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Description).HasMaxLength(1000);
            entity.Property(p => p.Price).HasColumnType("decimal(10,2)");
            entity.Property(p => p.Category).HasMaxLength(100);
            entity.Property(p => p.ImageUrl).HasMaxLength(500);
        });
    }
}
