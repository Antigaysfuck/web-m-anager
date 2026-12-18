using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Abstractions;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Entities;
using WarehouseManager.Core.Exceptions;

namespace WarehouseManager.Core.Services;

public class WarehouseService(IWarehouseDbContext db)
{
    public async Task<IReadOnlyList<WarehouseDto>> GetAllAsync(CancellationToken ct = default)
    {
        var warehouses = await db.Warehouses.AsNoTracking()
            .Include(w => w.StockItems)
            .ToListAsync(ct);

        return warehouses
            .OrderBy(w => w.Name, StringComparer.CurrentCulture)
            .Select(ToDto)
            .ToList();
    }

    public async Task<WarehouseDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var warehouse = await db.Warehouses.AsNoTracking()
            .Include(w => w.StockItems)
            .FirstOrDefaultAsync(w => w.Id == id, ct)
            ?? throw new NotFoundException($"Склад с идентификатором {id} не найден.");

        return ToDto(warehouse);
    }

    public async Task<WarehouseDto> CreateAsync(CreateWarehouseRequest request, CancellationToken ct = default)
    {
        var warehouse = new Warehouse
        {
            Name = request.Name.Trim(),
            Address = request.Address.Trim(),
            Capacity = request.Capacity,
            CreatedAt = DateTime.UtcNow
        };

        db.Warehouses.Add(warehouse);
        await db.SaveChangesAsync(ct);
        return ToDto(warehouse);
    }

    public async Task<WarehouseDto> UpdateAsync(int id, UpdateWarehouseRequest request, CancellationToken ct = default)
    {
        var warehouse = await db.Warehouses
            .Include(w => w.StockItems)
            .FirstOrDefaultAsync(w => w.Id == id, ct)
            ?? throw new NotFoundException($"Склад с идентификатором {id} не найден.");

        if (request.Capacity is not null)
        {
            var currentStock = warehouse.StockItems.Sum(s => s.Quantity);
            if (request.Capacity.Value < currentStock)
                throw new ConflictException(
                    $"Новая вместимость ({request.Capacity.Value} ед.) меньше текущего остатка на складе ({currentStock} ед.).");
        }

        warehouse.Name = request.Name.Trim();
        warehouse.Address = request.Address.Trim();
        warehouse.Capacity = request.Capacity;

        await db.SaveChangesAsync(ct);
        return ToDto(warehouse);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var warehouse = await db.Warehouses
            .Include(w => w.StockItems)
            .FirstOrDefaultAsync(w => w.Id == id, ct)
            ?? throw new NotFoundException($"Склад с идентификатором {id} не найден.");

        if (warehouse.StockItems.Any(s => s.Quantity > 0))
            throw new ConflictException("Нельзя удалить склад, на котором есть остатки товаров. Сначала переместите или спишите товар.");

        db.Warehouses.Remove(warehouse);
        await db.SaveChangesAsync(ct);
    }

    private static WarehouseDto ToDto(Warehouse warehouse) => new(
        warehouse.Id,
        warehouse.Name,
        warehouse.Address,
        warehouse.Capacity,
        warehouse.StockItems.Sum(s => s.Quantity),
        warehouse.StockItems.Count(s => s.Quantity > 0),
        warehouse.CreatedAt);
}
