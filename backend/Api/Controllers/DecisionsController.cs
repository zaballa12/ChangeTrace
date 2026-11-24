using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Decisions;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

[ApiController]
[Route("api/decisions")]
public class DecisionsController : ControllerBase
{
    private readonly IDecisionService _decisionService;

    public DecisionsController(IDecisionService decisionService)
    {
        _decisionService = decisionService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DecisionResponse>>> List(
        [FromQuery] int repositoryId, CancellationToken cancellationToken)
    {
        var decisions = await _decisionService.ListAsync(repositoryId, cancellationToken);

        return Ok(decisions);
    }

    [HttpPost]
    public async Task<ActionResult<DecisionResponse>> Create(
        [FromQuery] int repositoryId, SaveDecisionRequest request, CancellationToken cancellationToken)
    {
        return await _decisionService.CreateAsync(repositoryId, request, cancellationToken);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DecisionResponse>> Update(
        int id, SaveDecisionRequest request, CancellationToken cancellationToken)
    {
        return await _decisionService.UpdateAsync(id, request, cancellationToken);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _decisionService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }
}
