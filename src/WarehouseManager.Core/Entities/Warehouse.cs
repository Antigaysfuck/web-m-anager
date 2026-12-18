namespace WarehouseManager.Core.Entities;

/// <summary>Склад.</summary>
public class Warehouse
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Address { get; set; } = string.Empty;

    /// <summary>Максимальная вместимость в единицах хранения. null — без ограничения.</summary>
    public int? Capacity { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<StockItem> StockItems { get; set; } = new List<StockItem>();
}
