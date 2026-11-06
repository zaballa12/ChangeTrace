using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>
/// Consultas agregadas do dashboard. So HTTP: as consultas ficam no DashboardService.
/// Todas aceitam o mesmo recorte (repositoryId, from, to) na query string.
/// </summary>
[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private const int DefaultTopItems = 10;

    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> Summary(
        [FromQuery] DashboardFilterRequest filter, CancellationToken cancellationToken)
    {
        return await _dashboardService.GetSummaryAsync(filter, cancellationToken);
    }

    [HttpGet("by-criticality")]
    public async Task<ActionResult<IReadOnlyList<CountByCriticalityResponse>>> ByCriticality(
        [FromQuery] DashboardFilterRequest filter, CancellationToken cancellationToken)
    {
        var contagens = await _dashboardService.CountByCriticalityAsync(filter, cancellationToken);

        return Ok(contagens);
    }

    [HttpGet("by-change-type")]
    public async Task<ActionResult<IReadOnlyList<CountByChangeTypeResponse>>> ByChangeType(
        [FromQuery] DashboardFilterRequest filter, CancellationToken cancellationToken)
    {
        var contagens = await _dashboardService.CountByChangeTypeAsync(filter, cancellationToken);

        return Ok(contagens);
    }

    [HttpGet("by-author")]
    public async Task<ActionResult<IReadOnlyList<CountByAuthorResponse>>> ByAuthor(
        [FromQuery] DashboardFilterRequest filter,
        [FromQuery] int top = DefaultTopItems,
        CancellationToken cancellationToken = default)
    {
        var contagens = await _dashboardService.CountByAuthorAsync(filter, top, cancellationToken);

        return Ok(contagens);
    }

    /// <summary>Parte dos modulos, nao dos commits: um commit pode afetar varios.</summary>
    [HttpGet("by-module")]
    public async Task<ActionResult<IReadOnlyList<CountByModuleResponse>>> ByModule(
        [FromQuery] DashboardFilterRequest filter,
        [FromQuery] int top = DefaultTopItems,
        CancellationToken cancellationToken = default)
    {
        var contagens = await _dashboardService.CountByModuleAsync(filter, top, cancellationToken);

        return Ok(contagens);
    }

    /// <summary>Commits por dia, no fuso de quem consulta (timeZone, ex: America/Sao_Paulo).</summary>
    [HttpGet("by-day")]
    public async Task<ActionResult<IReadOnlyList<CountByDayResponse>>> ByDay(
        [FromQuery] DashboardFilterRequest filter,
        [FromQuery] string? timeZone,
        CancellationToken cancellationToken)
    {
        var contagens = await _dashboardService.CountByDayAsync(filter, timeZone, cancellationToken);

        return Ok(contagens);
    }
}
