using System.ComponentModel.DataAnnotations;

namespace WarehouseManager.Core.Dtos;

/// <summary>Склад с агрегированными показателями остатков.</summary>
public record WarehouseDto(
    int Id,
    string Name,
    string Address,
    int? Capacity,
    int TotalStock,
    int PositionsCount,
    DateTime CreatedAt);

/// <summary>Данные для создания склада.</summary>
public record CreateWarehouseRequest(
    [Required(ErrorMessage = "Укажите название склада.")]
    [StringLength(150, ErrorMessage = "Название не должно превышать 150 символов.")]
    string Name,
    [Required(ErrorMessage = "Укажите адрес склада.")]
    [StringLength(300, ErrorMessage = "Адрес не должен превышать 300 символов.")]
    string Address,
    [Range(1, 10_000_000, ErrorMessage = "Вместимость должна быть положительным числом.")]
    int? Capacity);

/// <summary>Данные для изменения склада.</summary>
public record UpdateWarehouseRequest(
    [Required(ErrorMessage = "Укажите название склада.")]
    [StringLength(150, ErrorMessage = "Название не должно превышать 150 символов.")]
    string Name,
    [Required(ErrorMessage = "Укажите адрес склада.")]
    [StringLength(300, ErrorMessage = "Адрес не должен превышать 300 символов.")]
    string Address,
    [Range(1, 10_000_000, ErrorMessage = "Вместимость должна быть положительным числом.")]
    int? Capacity);
