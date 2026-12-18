using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Exceptions;
using WarehouseManager.Core.Services;
using WarehouseManager.Tests.Helpers;

namespace WarehouseManager.Tests.Services;

public class ProductServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsFieldsAndNormalizesSku()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var service = new ProductService(db);

        var created = await service.CreateAsync(new CreateProductRequest(
            "  el-2000 ", " Монитор UltraView 27\" ", " Электроника ", " шт. ", 24990m, 3));

        Assert.True(created.Id > 0);
        Assert.Equal("EL-2000", created.Sku);
        Assert.Equal("Монитор UltraView 27\"", created.Name);
        Assert.Equal("Электроника", created.Category);
        Assert.Equal("шт.", created.Unit);
        Assert.Equal(24990m, created.Price);
        Assert.Equal(3, created.MinStock);
        Assert.Equal(0, created.TotalStock);
    }

    [Fact]
    public async Task CreateAsync_WhenDuplicateSku_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        await TestDb.SeedAsync(db);
        var service = new ProductService(db);

        var ex = await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(
            new CreateProductRequest("el-1001", "Другой товар", "Электроника", "шт.", 100m, 1)));

        Assert.Contains("EL-1001", ex.Message);
    }

    [Fact]
    public async Task GetAllAsync_FindsProductsByCyrillicSearchIgnoringCase()
    {
        var db = TestDb.Create();
        await using var _ = db;
        await TestDb.SeedAsync(db);
        await TestDb.AddProductAsync(db, "EL-1002", "Монитор UltraView 27\"");
        await TestDb.AddProductAsync(db, "OF-2001", "Кресло офисное ErgoComfort", category: "Мебель");
        var service = new ProductService(db);

        var byName = await service.GetAllAsync("НОУТ", null, 1, 20);
        var bySku = await service.GetAllAsync("el-10", null, 1, 20);

        var laptop = Assert.Single(byName.Items);
        Assert.Equal("Ноутбук ProBook 15", laptop.Name);
        Assert.Equal(2, bySku.TotalCount);
    }

    [Fact]
    public async Task GetAllAsync_FiltersByCategoryAndPaginates()
    {
        var db = TestDb.Create();
        await using var _ = db;
        await TestDb.SeedAsync(db);
        await TestDb.AddProductAsync(db, "EL-1002", "Монитор UltraView 27\"");
        await TestDb.AddProductAsync(db, "OF-2001", "Кресло офисное ErgoComfort", category: "Мебель");
        var service = new ProductService(db);

        var secondPage = await service.GetAllAsync(null, null, page: 2, pageSize: 2);
        var furniture = await service.GetAllAsync(null, "Мебель", 1, 20);

        Assert.Equal(3, secondPage.TotalCount);
        Assert.Equal(2, secondPage.TotalPages);
        Assert.Equal(2, secondPage.Page);
        Assert.Single(secondPage.Items);
        var chair = Assert.Single(furniture.Items);
        Assert.Equal("OF-2001", chair.Sku);
    }

    [Fact]
    public async Task UpdateAsync_ChangesFields()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new ProductService(db);

        var updated = await service.UpdateAsync(seed.Product.Id, new UpdateProductRequest(
            "Ноутбук ProBook 16", "Электроника", "шт.", 82990m, 4));

        Assert.Equal("Ноутбук ProBook 16", updated.Name);
        Assert.Equal(82990m, updated.Price);
        Assert.Equal(4, updated.MinStock);
        var stored = await db.Products.AsNoTracking().SingleAsync(p => p.Id == seed.Product.Id);
        Assert.Equal("Ноутбук ProBook 16", stored.Name);
        Assert.Equal(82990m, stored.Price);
    }

    [Fact]
    public async Task UpdateAsync_WhenProductMissing_ThrowsNotFound()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var service = new ProductService(db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(42, new UpdateProductRequest("Товар", "Категория", "шт.", 10m, 1)));
    }

    [Fact]
    public async Task DeleteAsync_WhenProductHasStock_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new ProductService(db);
        await new InventoryService(db).ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 1));

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(seed.Product.Id));

        Assert.True(await db.Products.AnyAsync(p => p.Id == seed.Product.Id));
    }

    [Fact]
    public async Task DeleteAsync_WhenProductHasNoStock_RemovesProduct()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var product = await TestDb.AddProductAsync(db, "ST-3001", "Бумага офисная А4", category: "Канцелярия");
        var service = new ProductService(db);

        await service.DeleteAsync(product.Id);

        Assert.False(await db.Products.AnyAsync(p => p.Id == product.Id));
    }

    [Fact]
    public async Task GetCategoriesAsync_ReturnsDistinctCategories()
    {
        var db = TestDb.Create();
        await using var _ = db;
        await TestDb.SeedAsync(db);
        await TestDb.AddProductAsync(db, "OF-2001", "Кресло офисное", category: "Мебель");
        await TestDb.AddProductAsync(db, "EL-1002", "Монитор", category: "Электроника");
        var service = new ProductService(db);

        var categories = await service.GetCategoriesAsync();

        Assert.Equal(new[] { "Мебель", "Электроника" }, categories);
    }
}
