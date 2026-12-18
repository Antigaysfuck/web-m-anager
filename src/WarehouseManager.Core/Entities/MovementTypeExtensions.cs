namespace WarehouseManager.Core.Entities;

public static class MovementTypeExtensions
{
    public static string ToRussianName(this MovementType type) => type switch
    {
        MovementType.Incoming => "Приход",
        MovementType.Outgoing => "Расход",
        MovementType.TransferOut => "Перемещение (списание)",
        MovementType.TransferIn => "Перемещение (зачисление)",
        MovementType.Adjustment => "Инвентаризация",
        _ => type.ToString()
    };
}
