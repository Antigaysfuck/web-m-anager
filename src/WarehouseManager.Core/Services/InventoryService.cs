using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Abstractions;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Entities;
using WarehouseManager.Core.Exceptions;

namespace WarehouseManager.Core.Services;

public class InventoryService(IWarehouseDbContext db)
{
    public async Task<IReadOnlyList<StockItemDto>> GetStockAsync(
        int? warehouseId = null,
        string? search = null,
        bool lowOnly = false,
        CancellationToken ct = default)
    {
        var query = db.StockItems.AsNoTracking()
            .Include(s => s.Product)
            .Include(s => s.Warehouse)
            .AsQueryable();

        if (warehouseId.HasValue)
            query = query.Where(s => s.WarehouseId == warehouseId.Value);

        var items = await query.ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            items = items
                .Where(s => s.Product.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                         || s.Product.Sku.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (lowOnly)
            items = items.Where(s => s.Quantity < s.Product.MinStock).ToList();

        return items
            .OrderBy(s => s.Warehouse.Name, StringComparer.CurrentCulture)
            .ThenBy(s => s.Product.Name, StringComparer.CurrentCulture)
            .Select(ToDto)
            .ToList();
    }

    public async Task<StockItemDto> ReceiveAsync(ReceiveStockRequest request, CancellationToken ct = default)
    {
        var (product, warehouse) = await LoadProductAndWarehouseAsync(request.ProductId, request.WarehouseId, ct);
        await EnsureCapacityAsync(warehouse, request.Quantity, ct);

        var now = DateTime.UtcNow;
        var item = await GetOrCreateStockItemAsync(product.Id, warehouse.Id, now, ct);
        item.Quantity += request.Quantity;
        item.UpdatedAt = now;

        db.Movements.Add(new StockMovement
        {
            ProductId = product.Id,
            WarehouseId = warehouse.Id,
            Type = MovementType.Incoming,
            Quantity = request.Quantity,
            Comment = NormalizeComment(request.Comment),
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        return ToDto(item, product, warehouse);
    }

    public async Task<StockItemDto> ShipAsync(ShipStockRequest request, CancellationToken ct = default)
    {
        var (product, warehouse) = await LoadProductAndWarehouseAsync(request.ProductId, request.WarehouseId, ct);
        var item = await db.StockItems
            .FirstOrDefaultAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouse.Id, ct);

        if (item is null || item.Quantity < request.Quantity)
        {
            var available = item?.Quantity ?? 0;
            throw new ConflictException(
                $"Недостаточно товара «{product.Name}» на складе «{warehouse.Name}». " +
                $"Доступно: {available} {product.Unit}, запрошено: {request.Quantity} {product.Unit}");
        }

        var now = DateTime.UtcNow;
        item.Quantity -= request.Quantity;
        item.UpdatedAt = now;

        db.Movements.Add(new StockMovement
        {
            ProductId = product.Id,
            WarehouseId = warehouse.Id,
            Type = MovementType.Outgoing,
            Quantity = -request.Quantity,
            Comment = NormalizeComment(request.Comment),
            CreatedAt = now
        });

        await db.SaveChangesAsync(ct);
        return ToDto(item, product, warehouse);
    }

    public async Task<StockItemDto> TransferAsync(TransferStockRequest request, CancellationToken ct = default)
    {
        if (request.FromWarehouseId == request.ToWarehouseId)
            throw new ValidationException("Склады отправления и назначения должны различаться.");

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.ProductId, ct)
            ?? throw new NotFoundException($"Товар с идентификатором {request.ProductId} не найден.");
        var from = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.FromWarehouseId, ct)
            ?? throw new NotFoundException($"Склад с идентификатором {request.FromWarehouseId} не найден.");
        var to = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == request.ToWarehouseId, ct)
            ?? throw new NotFoundException($"Склад с идентификатором {request.ToWarehouseId} не найден.");

        var sourceItem = await db.StockItems
            .FirstOrDefaultAsync(s => s.ProductId == product.Id && s.WarehouseId == from.Id, ct);

        if (sourceItem is null || sourceItem.Quantity < request.Quantity)
        {
            var available = sourceItem?.Quantity ?? 0;
            throw new ConflictException(
                $"Недостаточно товара «{product.Name}» на складе «{from.Name}». " +
                $"Доступно: {available} {product.Unit}, запрошено: {request.Quantity} {product.Unit}");
        }

        await EnsureCapacityAsync(to, request.Quantity, ct);

        var now = DateTime.UtcNow;
        var comment = NormalizeComment(request.Comment);

        sourceItem.Quantity -= request.Quantity;
        sourceItem.UpdatedAt = now;

        var destinationItem = await GetOrCreateStockItemAsync(product.Id, to.Id, now, ct);
        destinationItem.Quantity += request.Quantity;
        destinationItem.UpdatedAt = now;

        db.Movements.AddRange(
            new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = from.Id,
                Type = MovementType.TransferOut,
                Quantity = -request.Quantity,
                Comment = comment ?? $"Перемещение на склад «{to.Name}»",
                CreatedAt = now
            },
            new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = to.Id,
                Type = MovementType.TransferIn,
                Quantity = request.Quantity,
                Comment = comment ?? $"Перемещение со склада «{from.Name}»",
                CreatedAt = now
            });

        await db.SaveChangesAsync(ct);
        return ToDto(destinationItem, product, to);
    }

    public async Task<StockItemDto> AdjustAsync(AdjustStockRequest request, CancellationToken ct = default)
    {
        var (product, warehouse) = await LoadProductAndWarehouseAsync(request.ProductId, request.WarehouseId, ct);

        var now = DateTime.UtcNow;
        var item = await db.StockItems
            .FirstOrDefaultAsync(s => s.ProductId == product.Id && s.WarehouseId == warehouse.Id, ct);
        var currentQuantity = item?.Quantity ?? 0;
        var delta = request.NewQuantity - currentQuantity;

        if (delta > 0)
            await EnsureCapacityAsync(warehouse, delta, ct);

        if (item is null)
        {
            item = new StockItem
            {
                ProductId = product.Id,
                WarehouseId = warehouse.Id,
                Quantity = 0,
                UpdatedAt = now
            };
            db.StockItems.Add(item);
        }

        if (delta != 0)
        {
            item.Quantity = request.NewQuantity;
            item.UpdatedAt = now;

            db.Movements.Add(new StockMovement
            {
                ProductId = product.Id,
                WarehouseId = warehouse.Id,
                Type = MovementType.Adjustment,
                Quantity = delta,
                Comment = NormalizeComment(request.Comment) ?? "Корректировка по итогам инвентаризации",
                CreatedAt = now
            });
        }

        await db.SaveChangesAsync(ct);
        return ToDto(item, product, warehouse);
    }

    public async Task<IReadOnlyList<MovementDto>> GetMovementsAsync(
        int? productId = null,
        int? warehouseId = null,
        MovementType? type = null,
        int take = 50,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 200);

        var query = db.Movements.AsNoTracking()
            .Include(m => m.Product)
            .Include(m => m.Warehouse)
            .AsQueryable();

        if (productId.HasValue)
            query = query.Where(m => m.ProductId == productId.Value);
        if (warehouseId.HasValue)
            query = query.Where(m => m.WarehouseId == warehouseId.Value);
        if (type.HasValue)
            query = query.Where(m => m.Type == type.Value);

        var movements = await query
            .OrderByDescending(m => m.CreatedAt)
            .ThenByDescending(m => m.Id)
            .Take(take)
            .ToListAsync(ct);

        return movements.Select(m => new MovementDto(
            m.Id,
            m.CreatedAt,
            m.Type,
            m.Type.ToRussianName(),
            m.ProductId,
            m.Product.Name,
            m.Product.Sku,
            m.WarehouseId,
            m.Warehouse.Name,
            m.Quantity,
            m.Comment)).ToList();
    }

    public async Task<IReadOnlyList<LowStockDto>> GetLowStockAsync(CancellationToken ct = default)
    {
        var products = await db.Products.AsNoTracking()
            .Include(p => p.StockItems)
            .ToListAsync(ct);

        return products
            .Select(p => new { Product = p, Total = p.StockItems.Sum(s => s.Quantity) })
            .Where(x => x.Total < x.Product.MinStock)
            .Select(x => new LowStockDto(
                x.Product.Id,
                x.Product.Sku,
                x.Product.Name,
                x.Product.Category,
                x.Total,
                x.Product.MinStock,
                x.Product.MinStock - x.Total,
                x.Product.Price))
            .OrderByDescending(d => d.Shortage)
            .ThenBy(d => d.ProductName, StringComparer.CurrentCulture)
            .ToList();
    }

    public async Task<SummaryDto> GetSummaryAsync(CancellationToken ct = default)
    {
        var products = await db.Products.AsNoTracking()
            .Include(p => p.StockItems)
            .ToListAsync(ct);
        var warehouses = await db.Warehouses.AsNoTracking()
            .Include(w => w.StockItems)
            .ThenInclude(s => s.Product)
            .ToListAsync(ct);
        var movementsCount = await db.Movements.CountAsync(ct);

        var totalUnits = products.SelectMany(p => p.StockItems).Sum(s => s.Quantity);
        var totalValue = products.Sum(p => p.StockItems.Sum(s => s.Quantity) * p.Price);
        var lowStockCount = products.Count(p => p.StockItems.Sum(s => s.Quantity) < p.MinStock);

        var byCategory = products
            .GroupBy(p => p.Category)
            .Select(g => new CategorySummaryDto(
                g.Key,
                g.Count(),
                g.Sum(p => p.StockItems.Sum(s => s.Quantity)),
                g.Sum(p => p.StockItems.Sum(s => s.Quantity) * p.Price)))
            .OrderByDescending(c => c.StockValue)
            .ToList();

        var byWarehouse = warehouses
            .Select(w => new WarehouseSummaryDto(
                w.Id,
                w.Name,
                w.Address,
                w.StockItems.Sum(s => s.Quantity),
                w.StockItems.Sum(s => s.Quantity * s.Product.Price),
                w.StockItems.Count(s => s.Quantity > 0),
                w.Capacity))
            .OrderBy(w => w.Name, StringComparer.CurrentCulture)
            .ToList();

        return new SummaryDto(
            products.Count,
            warehouses.Count,
            totalUnits,
            totalValue,
            lowStockCount,
            movementsCount,
            byCategory,
            byWarehouse);
    }

    private async Task<(Product Product, Warehouse Warehouse)> LoadProductAndWarehouseAsync(
        int productId,
        int warehouseId,
        CancellationToken ct)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct)
            ?? throw new NotFoundException($"Товар с идентификатором {productId} не найден.");
        var warehouse = await db.Warehouses.FirstOrDefaultAsync(w => w.Id == warehouseId, ct)
            ?? throw new NotFoundException($"Склад с идентификатором {warehouseId} не найден.");

        return (product, warehouse);
    }

    private async Task EnsureCapacityAsync(Warehouse warehouse, int incomingQuantity, CancellationToken ct)
    {
        if (warehouse.Capacity is null)
            return;

        var current = await db.StockItems
            .Where(s => s.WarehouseId == warehouse.Id)
            .SumAsync(s => (int?)s.Quantity, ct) ?? 0;
        var free = warehouse.Capacity.Value - current;

        if (incomingQuantity > free)
            throw new ConflictException(
                $"Недостаточно места на складе «{warehouse.Name}»: свободно {Math.Max(free, 0)} ед., " +
                $"требуется разместить {incomingQuantity} ед.");
    }

    private async Task<StockItem> GetOrCreateStockItemAsync(int productId, int warehouseId, DateTime now, CancellationToken ct)
    {
        var item = await db.StockItems
            .FirstOrDefaultAsync(s => s.ProductId == productId && s.WarehouseId == warehouseId, ct);

        if (item is not null)
            return item;

        item = new StockItem
        {
            ProductId = productId,
            WarehouseId = warehouseId,
            Quantity = 0,
            UpdatedAt = now
        };
        db.StockItems.Add(item);
        return item;
    }

    private static string? NormalizeComment(string? comment) =>
        string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();

    private static StockItemDto ToDto(StockItem item) => ToDto(item, item.Product, item.Warehouse);

    private static StockItemDto ToDto(StockItem item, Product product, Warehouse warehouse) => new(
        product.Id,
        product.Sku,
        product.Name,
        product.Category,
        product.Unit,
        warehouse.Id,
        warehouse.Name,
        item.Quantity,
        product.Price,
        product.MinStock,
        item.Quantity < product.MinStock,
        item.Quantity * product.Price,
        item.UpdatedAt);
}
