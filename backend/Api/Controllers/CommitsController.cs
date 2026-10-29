using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>Consulta de commits. So HTTP: as consultas ficam no CommitService.</summary>
[ApiController]
[Route("api/commits")]
public class CommitsController : ControllerBase
{
    private readonly ICommitService _commitService;

    public CommitsController(ICommitService commitService)
    {
        _commitService = commitService;
    }

    /// <summary>Lista commits do mais recente para o mais antigo, com filtros opcionais.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<CommitListItemResponse>>> List(
        [FromQuery] ListCommitsRequest request, CancellationToken cancellationToken)
    {
        return await _commitService.ListAsync(request, cancellationToken);
    }

    /// <summary>Commit com arquivos alterados, analise e anotacoes.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CommitDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return await _commitService.GetAsync(id, cancellationToken);
    }
}
