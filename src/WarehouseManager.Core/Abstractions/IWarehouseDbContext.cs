using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Entities;

namespace WarehouseManager.Core.Abstractions;

/// <summary>Абстракция доступа к данным, реализуется в слое инфраструктуры через EF Core.</summary>
public interface IWarehouseDbContext
{
    DbSet<Product> Products { get; }

    DbSet<Warehouse> Warehouses { get; }

    DbSet<StockItem> StockItems { get; }

    DbSet<StockMovement> Movements { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
