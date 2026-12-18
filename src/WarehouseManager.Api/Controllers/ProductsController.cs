using Microsoft.AspNetCore.Mvc;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Services;

namespace WarehouseManager.Api.Controllers;

/// <summary>Управление номенклатурой товаров.</summary>
[ApiController]
[Route("api/products")]
[Produces("application/json")]
public class ProductsController(ProductService productService) : ControllerBase
{
    /// <summary>Получить список товаров с поиском, фильтром по категории и пагинацией.</summary>
    /// <param name="search">Поиск по наименованию или артикулу (без учёта регистра).</param>
    /// <param name="category">Фильтр по категории.</param>
    /// <param name="page">Номер страницы (начиная с 1).</param>
    /// <param name="pageSize">Размер страницы (от 1 до 100).</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet]
    [ProducesResponseType<PagedResult<ProductDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductDto>>> GetAll(
        [FromQuery] string? search,
        [FromQuery] string? category,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => Ok(await productService.GetAllAsync(search, category, page, pageSize, ct));

    /// <summary>Получить товар по идентификатору.</summary>
    /// <param name="id">Идентификатор товара.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken ct = default)
        => Ok(await productService.GetByIdAsync(id, ct));

    /// <summary>Получить список категорий товаров.</summary>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet("categories")]
    [ProducesResponseType<IReadOnlyList<string>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetCategories(CancellationToken ct = default)
        => Ok(await productService.GetCategoriesAsync(ct));

    /// <summary>Создать новый товар.</summary>
    /// <param name="request">Данные товара.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPost]
    [ProducesResponseType<ProductDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ProductDto>> Create(CreateProductRequest request, CancellationToken ct = default)
    {
        var created = await productService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Изменить товар.</summary>
    /// <param name="id">Идентификатор товара.</param>
    /// <param name="request">Новые данные товара.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType<ProductDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> Update(int id, UpdateProductRequest request, CancellationToken ct = default)
        => Ok(await productService.UpdateAsync(id, request, ct));

    /// <summary>Удалить товар. Удаление запрещено, пока на складах есть его остатки.</summary>
    /// <param name="id">Идентификатор товара.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        await productService.DeleteAsync(id, ct);
        return NoContent();
    }
}
