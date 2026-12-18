namespace WarehouseManager.Core.Dtos;

/// <summary>Товар, суммарный остаток которого ниже минимального запаса.</summary>
public record LowStockDto(
    int ProductId,
    string Sku,
    string ProductName,
    string Category,
    int TotalStock,
    int MinStock,
    int Shortage,
    decimal Price);

/// <summary>Сводка по категории товаров.</summary>
public record CategorySummaryDto(
    string Category,
    int ProductsCount,
    int TotalUnits,
    decimal StockValue);

/// <summary>Сводка по складу.</summary>
public record WarehouseSummaryDto(
    int WarehouseId,
    string Name,
    string Address,
    int TotalUnits,
    decimal StockValue,
    int PositionsCount,
    int? Capacity);

/// <summary>Общая сводка для панели управления.</summary>
public record SummaryDto(
    int ProductsCount,
    int WarehousesCount,
    int TotalUnits,
    decimal TotalStockValue,
    int LowStockCount,
    int TotalMovements,
    IReadOnlyList<CategorySummaryDto> ByCategory,
    IReadOnlyList<WarehouseSummaryDto> ByWarehouse);
