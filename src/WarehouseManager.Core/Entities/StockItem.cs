namespace WarehouseManager.Core.Entities;

/// <summary>Остаток товара на конкретном складе.</summary>
public class StockItem
{
    public int Id { get; set; }

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int WarehouseId { get; set; }

    public Warehouse Warehouse { get; set; } = null!;

    public int Quantity { get; set; }

    public DateTime UpdatedAt { get; set; }
}
