using Microsoft.AspNetCore.Mvc;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Entities;
using WarehouseManager.Core.Services;

namespace WarehouseManager.Api.Controllers;

/// <summary>Складские операции: остатки, приход, расход, перемещение, инвентаризация и журнал операций.</summary>
[ApiController]
[Route("api/stock")]
[Produces("application/json")]
public class StockController(InventoryService inventoryService) : ControllerBase
{
    /// <summary>Получить текущие остатки товаров на складах.</summary>
    /// <param name="warehouseId">Фильтр по складу.</param>
    /// <param name="search">Поиск по наименованию или артикулу товара.</param>
    /// <param name="lowOnly">Показывать только позиции с остатком ниже минимального запаса.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<StockItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<StockItemDto>>> GetStock(
        [FromQuery] int? warehouseId,
        [FromQuery] string? search,
        [FromQuery] bool lowOnly = false,
        CancellationToken ct = default)
        => Ok(await inventoryService.GetStockAsync(warehouseId, search, lowOnly, ct));

    /// <summary>Оформить приход товара на склад.</summary>
    /// <param name="request">Параметры прихода.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPost("receive")]
    [ProducesResponseType<StockItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockItemDto>> Receive(ReceiveStockRequest request, CancellationToken ct = default)
        => Ok(await inventoryService.ReceiveAsync(request, ct));

    /// <summary>Оформить расход (отгрузку) товара со склада.</summary>
    /// <param name="request">Параметры расхода.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPost("ship")]
    [ProducesResponseType<StockItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockItemDto>> Ship(ShipStockRequest request, CancellationToken ct = default)
        => Ok(await inventoryService.ShipAsync(request, ct));

    /// <summary>Переместить товар между складами.</summary>
    /// <param name="request">Параметры перемещения.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPost("transfer")]
    [ProducesResponseType<StockItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockItemDto>> Transfer(TransferStockRequest request, CancellationToken ct = default)
        => Ok(await inventoryService.TransferAsync(request, ct));

    /// <summary>Скорректировать остаток по итогам инвентаризации (установить фактическое количество).</summary>
    /// <param name="request">Параметры корректировки.</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpPost("adjust")]
    [ProducesResponseType<StockItemDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<StockItemDto>> Adjust(AdjustStockRequest request, CancellationToken ct = default)
        => Ok(await inventoryService.AdjustAsync(request, ct));

    /// <summary>Получить журнал складских операций (сначала новые).</summary>
    /// <param name="productId">Фильтр по товару.</param>
    /// <param name="warehouseId">Фильтр по складу.</param>
    /// <param name="type">Фильтр по типу операции.</param>
    /// <param name="take">Количество последних записей (от 1 до 200).</param>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet("movements")]
    [ProducesResponseType<IReadOnlyList<MovementDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MovementDto>>> GetMovements(
        [FromQuery] int? productId,
        [FromQuery] int? warehouseId,
        [FromQuery] MovementType? type,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
        => Ok(await inventoryService.GetMovementsAsync(productId, warehouseId, type, take, ct));
}
