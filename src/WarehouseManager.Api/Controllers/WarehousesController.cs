using Microsoft.AspNetCore.Mvc;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Services;

namespace WarehouseManager.Api.Controllers;

/// <summary>Управление складами.</summary>
[ApiController]
[Route("api/warehouses")]
[Produces("application/json")]
public class WarehousesController(WarehouseService warehouseService) : ControllerBase
{
    /// <summary>Получить список складов с показателями загрузки.</summary>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<WarehouseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WarehouseDto>>> GetAll(CancellationToken ct = default)
        => Ok(await warehouseService.GetAllAsync(ct));

    /// <summary>Получить склад по идентификатору.</summary>
    /// <param name="id">Идентификатор склада.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet("{id:int}")]
    [ProducesResponseType<WarehouseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WarehouseDto>> GetById(int id, CancellationToken ct = default)
        => Ok(await warehouseService.GetByIdAsync(id, ct));

    /// <summary>Создать новый склад.</summary>
    /// <param name="request">Данные склада.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPost]
    [ProducesResponseType<WarehouseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WarehouseDto>> Create(CreateWarehouseRequest request, CancellationToken ct = default)
    {
        var created = await warehouseService.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Изменить склад. Вместимость нельзя уменьшить ниже текущего остатка.</summary>
    /// <param name="id">Идентификатор склада.</param>
    /// <param name="request">Новые данные склада.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPut("{id:int}")]
    [ProducesResponseType<WarehouseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<WarehouseDto>> Update(int id, UpdateWarehouseRequest request, CancellationToken ct = default)
        => Ok(await warehouseService.UpdateAsync(id, request, ct));

    /// <summary>Удалить склад. Удаление запрещено, пока на складе есть остатки.</summary>
    /// <param name="id">Идентификатор склада.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct = default)
    {
        await warehouseService.DeleteAsync(id, ct);
        return NoContent();
    }
}
