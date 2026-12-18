using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Abstractions;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Entities;
using WarehouseManager.Core.Exceptions;

namespace WarehouseManager.Core.Services;

public class ProductService(IWarehouseDbContext db)
{
    public async Task<PagedResult<ProductDto>> GetAllAsync(
        string? search,
        string? category,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var products = await db.Products.AsNoTracking()
            .Include(p => p.StockItems)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(category))
        {
            var normalizedCategory = category.Trim();
            products = products
                .Where(p => string.Equals(p.Category, normalizedCategory, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        // Регистронезависимый поиск по кириллице выполняется в памяти:
        // встроенная функция lower() в SQLite работает только с ASCII.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            products = products
                .Where(p => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                         || p.Sku.Contains(term, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        var totalCount = products.Count;
        var items = products
            .OrderBy(p => p.Name, StringComparer.CurrentCulture)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(ToDto)
            .ToList();

        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<ProductDto>(items, totalCount, page, pageSize, totalPages);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException($"Товар с идентификатором {id} не найден.");

        return ToDto(product);
    }

    public async Task<IReadOnlyList<string>> GetCategoriesAsync(CancellationToken ct = default)
    {
        var categories = await db.Products.AsNoTracking()
            .Select(p => p.Category)
            .Distinct()
            .ToListAsync(ct);

        return categories.OrderBy(c => c, StringComparer.CurrentCulture).ToList();
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken ct = default)
    {
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Sku == sku, ct))
            throw new ConflictException($"Товар с артикулом «{sku}» уже существует.");

        var product = new Product
        {
            Sku = sku,
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Unit = request.Unit.Trim(),
            Price = request.Price,
            MinStock = request.MinStock,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return ToDto(product);
    }

    public async Task<ProductDto> UpdateAsync(int id, UpdateProductRequest request, CancellationToken ct = default)
    {
        var product = await db.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException($"Товар с идентификатором {id} не найден.");

        product.Name = request.Name.Trim();
        product.Category = request.Category.Trim();
        product.Unit = request.Unit.Trim();
        product.Price = request.Price;
        product.MinStock = request.MinStock;

        await db.SaveChangesAsync(ct);
        return ToDto(product);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products
            .Include(p => p.StockItems)
            .FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException($"Товар с идентификатором {id} не найден.");

        if (product.StockItems.Any(s => s.Quantity > 0))
            throw new ConflictException("Нельзя удалить товар, пока на складах есть его остатки. Сначала спишите остаток.");

        db.Products.Remove(product);
        await db.SaveChangesAsync(ct);
    }

    private static ProductDto ToDto(Product product) => new(
        product.Id,
        product.Sku,
        product.Name,
        product.Category,
        product.Unit,
        product.Price,
        product.MinStock,
        product.StockItems.Sum(s => s.Quantity),
        product.CreatedAt);
}
