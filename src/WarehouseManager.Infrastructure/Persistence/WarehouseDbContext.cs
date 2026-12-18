using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using WarehouseManager.Core.Abstractions;
using WarehouseManager.Core.Entities;

namespace WarehouseManager.Infrastructure.Persistence;

public class WarehouseDbContext(DbContextOptions<WarehouseDbContext> options)
    : DbContext(options), IWarehouseDbContext
{
    public DbSet<Product> Products => Set<Product>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<StockItem> StockItems => Set<StockItem>();

    public DbSet<StockMovement> Movements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // SQLite не хранит DateTimeKind, поэтому помечаем даты как UTC при чтении из БД.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            value => value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Sku).HasMaxLength(32).IsRequired();
            entity.HasIndex(p => p.Sku).IsUnique();
            entity.Property(p => p.Name).HasMaxLength(200).IsRequired();
            entity.Property(p => p.Category).HasMaxLength(100).IsRequired();
            entity.Property(p => p.Unit).HasMaxLength(16).IsRequired();
            entity.Property(p => p.Price).HasPrecision(18, 2);
            entity.Property(p => p.CreatedAt).HasConversion(utcConverter);
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.HasKey(w => w.Id);
            entity.Property(w => w.Name).HasMaxLength(150).IsRequired();
            entity.Property(w => w.Address).HasMaxLength(300).IsRequired();
            entity.Property(w => w.CreatedAt).HasConversion(utcConverter);
            entity.ToTable(t => t.HasCheckConstraint("CK_Warehouses_Capacity", "\"Capacity\" IS NULL OR \"Capacity\" > 0"));
        });

        modelBuilder.Entity<StockItem>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.HasIndex(s => new { s.ProductId, s.WarehouseId }).IsUnique();
            entity.Property(s => s.UpdatedAt).HasConversion(utcConverter);
            entity.HasOne(s => s.Product)
                .WithMany(p => p.StockItems)
                .HasForeignKey(s => s.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(s => s.Warehouse)
                .WithMany(w => w.StockItems)
                .HasForeignKey(s => s.WarehouseId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.ToTable(t => t.HasCheckConstraint("CK_StockItems_Quantity", "\"Quantity\" >= 0"));
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.Property(m => m.Type).HasConversion<string>().HasMaxLength(32).IsRequired();
            entity.Property(m => m.Comment).HasMaxLength(300);
            entity.Property(m => m.CreatedAt).HasConversion(utcConverter);
            entity.HasIndex(m => m.CreatedAt);
            entity.HasOne(m => m.Product)
                .WithMany()
                .HasForeignKey(m => m.ProductId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(m => m.Warehouse)
                .WithMany()
                .HasForeignKey(m => m.WarehouseId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
