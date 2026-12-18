namespace WarehouseManager.Core.Entities;

/// <summary>Тип складской операции.</summary>
public enum MovementType
{
    /// <summary>Приход от поставщика.</summary>
    Incoming = 1,

    /// <summary>Расход (отгрузка).</summary>
    Outgoing = 2,

    /// <summary>Перемещение — списание с исходного склада.</summary>
    TransferOut = 3,

    /// <summary>Перемещение — зачисление на целевой склад.</summary>
    TransferIn = 4,

    /// <summary>Корректировка по итогам инвентаризации.</summary>
    Adjustment = 5
}

/// <summary>Запись журнала складских операций.</summary>
public class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; } = null!;

    public MovementType Type { get; set; }

    /// <summary>Изменение остатка со знаком: положительное — приход, отрицательное — расход.</summary>
    public int Quantity { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }
}
