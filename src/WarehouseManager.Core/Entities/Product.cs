namespace WarehouseManager.Core.Entities;

/// <summary>Товар (позиция номенклатуры).</summary>
public class Product
{
    public int Id { get; set; }

    /// <summary>Уникальный артикул товара.</summary>
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    /// <summary>Единица измерения: шт., упак., кг и т. д.</summary>
    public string Unit { get; set; } = "шт.";

    public decimal Price { get; set; }

    /// <summary>Минимальный (неснижаемый) запас суммарно по всем складам.</summary>
    public int MinStock { get; set; }

    public DateTime CreatedAt { get; set; }

    public ICollection<StockItem> StockItems { get; set; } = new List<StockItem>();
}
