using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Commits;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>Commits. So HTTP: as consultas ficam no CommitService e a fila no CommitQueueService.</summary>
[ApiController]
[Route("api/commits")]
public class CommitsController : ControllerBase
{
    private readonly ICommitService _commitService;
    private readonly ICommitQueueService _commitQueueService;

    public CommitsController(ICommitService commitService, ICommitQueueService commitQueueService)
    {
        _commitService = commitService;
        _commitQueueService = commitQueueService;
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

    /// <summary>Manda o commit pra fila de analise, mesmo que ja tenha sido analisado.</summary>
    [HttpPost("{id:int}/analyze")]
    public async Task<ActionResult<CommitDetailResponse>> Analyze(int id, CancellationToken cancellationToken)
    {
        await _commitQueueService.QueueCommitAsync(id, cancellationToken);

        return await _commitService.GetAsync(id, cancellationToken);
    }
}
