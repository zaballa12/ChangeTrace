using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Commits;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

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

    [HttpGet]
    public async Task<ActionResult<PagedResult<CommitListItemResponse>>> List(
        [FromQuery] ListCommitsRequest request, CancellationToken cancellationToken)
    {
        return await _commitService.ListAsync(request, cancellationToken);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CommitDetailResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return await _commitService.GetAsync(id, cancellationToken);
    }

    [HttpPost("{id:int}/analyze")]
    public async Task<ActionResult<CommitDetailResponse>> Analyze(int id, CancellationToken cancellationToken)
    {
        await _commitQueueService.QueueCommitAsync(id, cancellationToken);

        return await _commitService.GetAsync(id, cancellationToken);
    }
}
