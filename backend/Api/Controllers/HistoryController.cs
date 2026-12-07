using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.History;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

[ApiController]
[Route("api/history")]
public class HistoryController : ControllerBase
{
    private readonly IHistoryService _historyService;

    public HistoryController(IHistoryService historyService)
    {
        _historyService = historyService;
    }

    [HttpPost("ask")]
    public async Task<ActionResult<HistoryAnswerResponse>> Ask(
        [FromQuery] int repositoryId, AskHistoryRequest request, CancellationToken cancellationToken)
    {
        return await _historyService.AskAsync(repositoryId, request.Question, cancellationToken);
    }
}
