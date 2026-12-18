using Microsoft.AspNetCore.Mvc;
using WarehouseManager.Core.Dtos;
using WarehouseManager.Core.Services;

namespace WarehouseManager.Api.Controllers;

/// <summary>Аналитические отчёты по складам и запасам.</summary>
[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController(InventoryService inventoryService) : ControllerBase
{
    /// <summary>Получить общую сводку: количество товаров и складов, стоимость запасов, разбивку по категориям и складам.</summary>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet("summary")]
    [ProducesResponseType<SummaryDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SummaryDto>> GetSummary(CancellationToken ct = default)
        => Ok(await inventoryService.GetSummaryAsync(ct));

    /// <summary>Получить список товаров, суммарный остаток которых ниже минимального запаса.</summary>
    /// <param name="ct">Токен отмены запроса.</param>
    [HttpGet("low-stock")]
    [ProducesResponseType<IReadOnlyList<LowStockDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LowStockDto>>> GetLowStock(CancellationToken ct = default)
        => Ok(await inventoryService.GetLowStockAsync(ct));
}
