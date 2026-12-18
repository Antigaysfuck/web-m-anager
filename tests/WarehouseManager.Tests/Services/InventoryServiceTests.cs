using Microsoft.EntityFrameworkCore;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Entities;
using WarehouseManager.Core.Exceptions;
using WarehouseManager.Core.Services;
using WarehouseManager.Tests.Helpers;

namespace WarehouseManager.Tests.Services;

public class InventoryServiceTests
{
    [Fact]
    public async Task ReceiveAsync_CreatesStockItemAndIncomingMovement()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);

        var result = await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10, "Поставка"));

        Assert.Equal(10, result.Quantity);
        Assert.Equal(seed.Main.Id, result.WarehouseId);
        var stockItem = await db.StockItems.SingleAsync();
        Assert.Equal(10, stockItem.Quantity);
        var movement = await db.Movements.SingleAsync();
        Assert.Equal(MovementType.Incoming, movement.Type);
        Assert.Equal(10, movement.Quantity);
        Assert.Equal("Поставка", movement.Comment);
    }

    [Fact]
    public async Task ReceiveAsync_WhenWarehouseCapacityExceeded_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db, mainCapacity: 100);
        var service = new InventoryService(db);

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 101)));

        Assert.Contains("Недостаточно места", ex.Message);
        Assert.Empty(await db.StockItems.ToListAsync());
        Assert.Empty(await db.Movements.ToListAsync());
    }

    [Fact]
    public async Task ReceiveAsync_WhenProductMissing_ThrowsNotFound()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.ReceiveAsync(new ReceiveStockRequest(999, seed.Main.Id, 1)));
    }

    [Fact]
    public async Task ShipAsync_DecreasesStockAndWritesOutgoingMovement()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));

        var result = await service.ShipAsync(new ShipStockRequest(seed.Product.Id, seed.Main.Id, 4, "Заказ № 1"));

        Assert.Equal(6, result.Quantity);
        Assert.Equal(6, (await db.StockItems.SingleAsync()).Quantity);
        var outgoing = await db.Movements.SingleAsync(m => m.Type == MovementType.Outgoing);
        Assert.Equal(-4, outgoing.Quantity);
        Assert.Equal("Заказ № 1", outgoing.Comment);
    }

    [Fact]
    public async Task ShipAsync_WhenInsufficientStock_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 5));

        var ex = await Assert.ThrowsAsync<ConflictException>(() =>
            service.ShipAsync(new ShipStockRequest(seed.Product.Id, seed.Main.Id, 6)));

        Assert.Contains("Недостаточно товара", ex.Message);
        Assert.Equal(5, (await db.StockItems.SingleAsync()).Quantity);
        Assert.Equal(1, await db.Movements.CountAsync());
    }

    [Fact]
    public async Task TransferAsync_MovesStockBetweenWarehousesAndWritesTwoMovements()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));

        var result = await service.TransferAsync(
            new TransferStockRequest(seed.Product.Id, seed.Main.Id, seed.North.Id, 4, "Перевод"));

        Assert.Equal(4, result.Quantity);
        Assert.Equal(seed.North.Id, result.WarehouseId);

        var source = await db.StockItems.SingleAsync(s => s.WarehouseId == seed.Main.Id);
        var destination = await db.StockItems.SingleAsync(s => s.WarehouseId == seed.North.Id);
        Assert.Equal(6, source.Quantity);
        Assert.Equal(4, destination.Quantity);

        var transferOut = await db.Movements.SingleAsync(m => m.Type == MovementType.TransferOut);
        var transferIn = await db.Movements.SingleAsync(m => m.Type == MovementType.TransferIn);
        Assert.Equal(-4, transferOut.Quantity);
        Assert.Equal(4, transferIn.Quantity);
        Assert.Equal("Перевод", transferOut.Comment);
        Assert.Equal("Перевод", transferIn.Comment);
    }

    [Fact]
    public async Task TransferAsync_WhenSameWarehouse_ThrowsValidation()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);

        await Assert.ThrowsAsync<ValidationException>(() =>
            service.TransferAsync(new TransferStockRequest(seed.Product.Id, seed.Main.Id, seed.Main.Id, 1)));
    }

    [Fact]
    public async Task TransferAsync_WhenInsufficientStock_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 5));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.TransferAsync(new TransferStockRequest(seed.Product.Id, seed.Main.Id, seed.North.Id, 6)));

        Assert.Equal(5, (await db.StockItems.SingleAsync()).Quantity);
    }

    [Fact]
    public async Task TransferAsync_WhenDestinationHasNoFreeSpace_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db, northCapacity: 3);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.TransferAsync(new TransferStockRequest(seed.Product.Id, seed.Main.Id, seed.North.Id, 4)));

        Assert.Equal(10, (await db.StockItems.SingleAsync()).Quantity);
        Assert.Equal(0, await db.Movements.CountAsync(m => m.Type == MovementType.TransferOut));
    }

    [Fact]
    public async Task AdjustAsync_SetsAbsoluteQuantityAndRecordsDelta()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));

        var result = await service.AdjustAsync(new AdjustStockRequest(seed.Product.Id, seed.Main.Id, 7, "Недостача"));

        Assert.Equal(7, result.Quantity);
        Assert.Equal(7, (await db.StockItems.SingleAsync()).Quantity);
        var adjustment = await db.Movements.SingleAsync(m => m.Type == MovementType.Adjustment);
        Assert.Equal(-3, adjustment.Quantity);
        Assert.Equal("Недостача", adjustment.Comment);
    }

    [Fact]
    public async Task AdjustAsync_WhenNoStockItem_CreatesStockItem()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);

        var result = await service.AdjustAsync(new AdjustStockRequest(seed.Product.Id, seed.North.Id, 5));

        Assert.Equal(5, result.Quantity);
        Assert.Equal(5, (await db.StockItems.SingleAsync()).Quantity);
        var adjustment = await db.Movements.SingleAsync();
        Assert.Equal(MovementType.Adjustment, adjustment.Type);
        Assert.Equal(5, adjustment.Quantity);
        Assert.Equal("Корректировка по итогам инвентаризации", adjustment.Comment);
    }

    [Fact]
    public async Task AdjustAsync_WhenTargetExceedsCapacity_ThrowsConflict()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db, mainCapacity: 100);
        var service = new InventoryService(db);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.AdjustAsync(new AdjustStockRequest(seed.Product.Id, seed.Main.Id, 101)));
    }

    [Fact]
    public async Task GetLowStockAsync_ReturnsOnlyProductsBelowMinimum()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var monitor = await TestDb.AddProductAsync(db, "EL-1002", "Монитор UltraView 27\"", price: 24990m, minStock: 2);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 3));
        await service.ReceiveAsync(new ReceiveStockRequest(monitor.Id, seed.Main.Id, 2));

        var lowStock = await service.GetLowStockAsync();

        var item = Assert.Single(lowStock);
        Assert.Equal(seed.Product.Id, item.ProductId);
        Assert.Equal(3, item.TotalStock);
        Assert.Equal(5, item.MinStock);
        Assert.Equal(2, item.Shortage);
    }

    [Fact]
    public async Task GetStockAsync_FiltersByWarehouseSearchAndLowOnly()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var monitor = await TestDb.AddProductAsync(db, "EL-1002", "Монитор UltraView 27\"", price: 24990m, minStock: 2);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 3));
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.North.Id, 10));
        await service.ReceiveAsync(new ReceiveStockRequest(monitor.Id, seed.Main.Id, 8));

        var mainStock = await service.GetStockAsync(warehouseId: seed.Main.Id);
        var found = await service.GetStockAsync(search: "монитор");
        var lowOnly = await service.GetStockAsync(lowOnly: true);

        Assert.Equal(2, mainStock.Count);
        var foundItem = Assert.Single(found);
        Assert.Equal("Монитор UltraView 27\"", foundItem.ProductName);
        var lowItem = Assert.Single(lowOnly);
        Assert.Equal(seed.Product.Id, lowItem.ProductId);
        Assert.Equal(seed.Main.Id, lowItem.WarehouseId);
        Assert.True(lowItem.IsLowStock);
    }

    [Fact]
    public async Task GetMovementsAsync_ReturnsNewestFirstAndFiltersByType()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));
        await service.ShipAsync(new ShipStockRequest(seed.Product.Id, seed.Main.Id, 3));
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.North.Id, 2));

        var all = await service.GetMovementsAsync();
        var outgoing = await service.GetMovementsAsync(type: MovementType.Outgoing);

        Assert.Equal(3, all.Count);
        Assert.Equal(MovementType.Incoming, all[0].Type);
        Assert.Equal(seed.North.Id, all[0].WarehouseId);
        Assert.Equal("Приход", all[0].TypeName);
        var outgoingMovement = Assert.Single(outgoing);
        Assert.Equal(-3, outgoingMovement.Quantity);
        Assert.Equal("Расход", outgoingMovement.TypeName);
    }

    [Fact]
    public async Task GetSummaryAsync_ComputesTotalsByCategoryAndWarehouse()
    {
        var db = TestDb.Create();
        await using var _ = db;
        var seed = await TestDb.SeedAsync(db);
        var accessory = await TestDb.AddProductAsync(db, "AC-1001", "Мышь беспроводная", category: "Аксессуары", price: 100m, minStock: 10);
        var service = new InventoryService(db);
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.Main.Id, 10));
        await service.ReceiveAsync(new ReceiveStockRequest(seed.Product.Id, seed.North.Id, 2));
        await service.ReceiveAsync(new ReceiveStockRequest(accessory.Id, seed.Main.Id, 4));

        var summary = await service.GetSummaryAsync();

        Assert.Equal(2, summary.ProductsCount);
        Assert.Equal(2, summary.WarehousesCount);
        Assert.Equal(16, summary.TotalUnits);
        Assert.Equal(900_280m, summary.TotalStockValue);
        Assert.Equal(1, summary.LowStockCount);
        Assert.Equal(3, summary.TotalMovements);
        Assert.Equal(2, summary.ByCategory.Count);

        var electronics = summary.ByCategory.Single(c => c.Category == "Электроника");
        Assert.Equal(1, electronics.ProductsCount);
        Assert.Equal(12, electronics.TotalUnits);
        Assert.Equal(899_880m, electronics.StockValue);

        var main = summary.ByWarehouse.Single(w => w.WarehouseId == seed.Main.Id);
        Assert.Equal(14, main.TotalUnits);
        Assert.Equal(750_300m, main.StockValue);
        Assert.Equal(2, main.PositionsCount);
        Assert.Equal(100, main.Capacity);

        var north = summary.ByWarehouse.Single(w => w.WarehouseId == seed.North.Id);
        Assert.Equal(2, north.TotalUnits);
        Assert.Equal(149_980m, north.StockValue);
    }
}
