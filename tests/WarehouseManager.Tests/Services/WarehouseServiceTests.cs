using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Exceptions;
using WarehouseManager.Core.Services;
using WarehouseManager.Tests.Helpers;

namespace WarehouseManager.Tests.Services;

public class WarehouseServiceTests
{
    [Fact]
    public async Task CreateAsync_TrimsFields()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var service = new WarehouseService(db);

        var created = await service.CreateAsync(new CreateWarehouseRequest(
            "  Южный склад ", "  г. Краснодар, ул. Южная, д. 5 ", 300));

        Assert.True(created.Id > 0);
        Assert.Equal("Южный склад", created.Name);
        Assert.Equal("г. Краснодар, ул. Южная, д. 5", created.Address);
        Assert.Equal(300, created.Capacity);
        Assert.Equal(0, created.TotalStock);
        Assert.Equal(0, created.PositionsCount);
    }

    [Fact]
    public async Task GetAllAsync_ReturnsStockIndicators()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        await new InventoryService(db).ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));
        var service = new WarehouseService(db);

        var warehouses = await service.GetAllAsync();

        Assert.Equal(2, warehouses.Count);
        var main = warehouses.Single(w => w.Id == seed.Main.Id);
        Assert.Equal(10, main.TotalStock);
        Assert.Equal(1, main.PositionsCount);
        var north = warehouses.Single(w => w.Id == seed.North.Id);
        Assert.Equal(0, north.TotalStock);
        Assert.Equal(0, north.PositionsCount);
    }

    [Fact]
    public async Task UpdateAsync_WhenCapacityBelowCurrentStock_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db, mainCapacity: 100);
        await new InventoryService(db).ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));
        var service = new WarehouseService(db);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.UpdateAsync(seed.Main.Id, new UpdateWarehouseRequest("Главный склад", "г. Москва", 5)));

        var updated = await service.UpdateAsync(seed.Main.Id, new UpdateWarehouseRequest("Главный склад", "г. Москва", 50));
        Assert.Equal(50, updated.Capacity);
    }

    [Fact]
    public async Task DeleteAsync_WhenWarehouseHasStock_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        await new InventoryService(db).ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 1));
        var service = new WarehouseService(db);

        await Assert.ThrowsAsync<ConflictException>(() => service.DeleteAsync(seed.Main.Id));

        Assert.True(await db.Warehouses.AnyAsync(w => w.Id == seed.Main.Id));
    }

    [Fact]
    public async Task DeleteAsync_WhenWarehouseIsEmpty_RemovesWarehouse()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new WarehouseService(db);

        await service.DeleteAsync(seed.North.Id);

        Assert.False(await db.Warehouses.AnyAsync(w => w.Id == seed.North.Id));
    }

    [Fact]
    public async Task GetByIdAsync_WhenWarehouseMissing_ThrowsNotFound()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var service = new WarehouseService(db);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(123));
    }
}
