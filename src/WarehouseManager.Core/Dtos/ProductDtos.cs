using System.ComponentModel.DataAnnotations;

namespace WarehouseManager.Core.Dtos;

/// <summary>Товар с суммарным остатком по всем складам.</summary>
public record ProductDto(
    int Id,
    string Sku,
    string Name,
    string Category,
    string Unit,
    decimal Price,
    int MinStock,
    int TotalStock,
    DateTime CreatedAt);

/// <summary>Данные для создания товара.</summary>
public record CreateProductRequest(
    [Required(ErrorMessage = "Укажите артикул.")]
    [StringLength(32, MinimumLength = 2, ErrorMessage = "Артикул должен содержать от 2 до 32 символов.")]
    string Sku,
    [Required(ErrorMessage = "Укажите наименование товара.")]
    [StringLength(200, ErrorMessage = "Наименование не должно превышать 200 символов.")]
    string Name,
    [Required(ErrorMessage = "Укажите категорию.")]
    [StringLength(100, ErrorMessage = "Категория не должна превышать 100 символов.")]
    string Category,
    [Required(ErrorMessage = "Укажите единицу измерения.")]
    [StringLength(16, ErrorMessage = "Единица измерения не должна превышать 16 символов.")]
    string Unit,
    [Range(0.01, 1_000_000_000, ErrorMessage = "Цена должна быть больше нуля.")]
    decimal Price,
    [Range(0, 1_000_000, ErrorMessage = "Минимальный запас не может быть отрицательным.")]
    int MinStock);

/// <summary>Данные для изменения товара (артикул не меняется).</summary>
public record UpdateProductRequest(
    [Required(ErrorMessage = "Укажите наименование товара.")]
    [StringLength(200, ErrorMessage = "Наименование не должно превышать 200 символов.")]
    string Name,
    [Required(ErrorMessage = "Укажите категорию.")]
    [StringLength(100, ErrorMessage = "Категория не должна превышать 100 символов.")]
    string Category,
    [Required(ErrorMessage = "Укажите единицу измерения.")]
    [StringLength(16, ErrorMessage = "Единица измерения не должна превышать 16 символов.")]
    string Unit,
    [Range(0.01, 1_000_000_000, ErrorMessage = "Цена должна быть больше нуля.")]
    decimal Price,
    [Range(0, 1_000_000, ErrorMessage = "Минимальный запас не может быть отрицательным.")]
    int MinStock);

/// <summary>Страница результатов запроса.</summary>
public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize,
    int TotalPages);
