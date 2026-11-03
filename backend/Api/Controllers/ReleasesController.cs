using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>Consulta de releases. So HTTP: as consultas ficam no ReleaseQueryService.</summary>
[ApiController]
[Route("api/releases")]
public class ReleasesController : ControllerBase
{
    private readonly IReleaseQueryService _releaseQueryService;

    public ReleasesController(IReleaseQueryService releaseQueryService)
    {
        _releaseQueryService = releaseQueryService;
    }

    /// <summary>Releases com filtros: rascunhos primeiro, depois da mais recente pra mais antiga.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<ReleaseListItemResponse>>> List(
        [FromQuery] ListReleasesRequest request, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.ListAsync(request, cancellationToken);
    }

    /// <summary>Resumo dos commits que ainda nao sairam em nenhuma versao.</summary>
    [HttpGet("unreleased")]
    public async Task<ActionResult<UnreleasedSummaryResponse>> Unreleased(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.GetUnreleasedAsync(repositoryId, cancellationToken);
    }

    /// <summary>Release com o mini dashboard e os commits.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReleaseDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return await _releaseQueryService.GetAsync(id, cancellationToken);
    }
}
