using System.ComponentModel.DataAnnotations;
using WarehouseManager.Core.Entities;

namespace WarehouseManager.Core.Dtos;

/// <summary>Остаток товара на складе.</summary>
public record StockItemDto(
    int ProductId,
    string Sku,
    string ProductName,
    string Category,
    string Unit,
    int WarehouseId,
    string WarehouseName,
    int Quantity,
    decimal Price,
    int MinStock,
    bool IsLowStock,
    decimal StockValue,
    DateTime UpdatedAt);

/// <summary>Приход товара на склад.</summary>
public record ReceiveStockRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Укажите товар.")]
    int ProductId,
    [Range(1, int.MaxValue, ErrorMessage = "Укажите склад.")]
    int WarehouseId,
    [Range(1, int.MaxValue, ErrorMessage = "Количество должно быть больше нуля.")]
    int Quantity,
    [StringLength(300, ErrorMessage = "Комментарий не должен превышать 300 символов.")]
    string? Comment = null);

/// <summary>Расход (отгрузка) товара со склада.</summary>
public record ShipStockRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Укажите товар.")]
    int ProductId,
    [Range(1, int.MaxValue, ErrorMessage = "Укажите склад.")]
    int WarehouseId,
    [Range(1, int.MaxValue, ErrorMessage = "Количество должно быть больше нуля.")]
    int Quantity,
    [StringLength(300, ErrorMessage = "Комментарий не должен превышать 300 символов.")]
    string? Comment = null);

/// <summary>Перемещение товара между складами.</summary>
public record TransferStockRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Укажите товар.")]
    int ProductId,
    [Range(1, int.MaxValue, ErrorMessage = "Укажите склад-отправитель.")]
    int FromWarehouseId,
    [Range(1, int.MaxValue, ErrorMessage = "Укажите склад-получатель.")]
    int ToWarehouseId,
    [Range(1, int.MaxValue, ErrorMessage = "Количество должно быть больше нуля.")]
    int Quantity,
    [StringLength(300, ErrorMessage = "Комментарий не должен превышать 300 символов.")]
    string? Comment = null);

/// <summary>Корректировка остатка по итогам инвентаризации.</summary>
public record AdjustStockRequest(
    [Range(1, int.MaxValue, ErrorMessage = "Укажите товар.")]
    int ProductId,
    [Range(1, int.MaxValue, ErrorMessage = "Укажите склад.")]
    int WarehouseId,
    [Range(0, 1_000_000_000, ErrorMessage = "Новое количество не может быть отрицательным.")]
    int NewQuantity,
    [StringLength(300, ErrorMessage = "Комментарий не должен превышать 300 символов.")]
    string? Comment = null);

/// <summary>Запись журнала складских операций.</summary>
public record MovementDto(
    int Id,
    DateTime CreatedAt,
    MovementType Type,
    string TypeName,
    int ProductId,
    string ProductName,
    string Sku,
    int WarehouseId,
    string WarehouseName,
    int Quantity,
    string? Comment);
