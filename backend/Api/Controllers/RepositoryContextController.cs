using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

[ApiController]
[Route("api/repositories/{repositoryId:int}/context")]
public class RepositoryContextController : ControllerBase
{
    private readonly IRepositoryContextService _contextService;

    public RepositoryContextController(IRepositoryContextService contextService)
    {
        _contextService = contextService;
    }

    [HttpGet]
    public async Task<ActionResult<RepositoryContextResponse>> Get(
        int repositoryId, CancellationToken cancellationToken)
    {
        return await _contextService.GetAsync(repositoryId, cancellationToken);
    }

    [HttpPut]
    public async Task<ActionResult<RepositoryContextResponse>> Update(
        int repositoryId, UpdateRepositoryContextRequest request, CancellationToken cancellationToken)
    {
        return await _contextService.UpdateAsync(repositoryId, request, cancellationToken);
    }

    /// <summary>
    /// Apaga resumo e modulos (as instrucoes adicionais ficam) e coloca o repositorio
    /// na fila de mapeamento. Ate terminar, os commits do repositorio esperam.
    /// </summary>
    [HttpPost("remap")]
    public async Task<ActionResult<RepositoryContextResponse>> Remap(
        int repositoryId, CancellationToken cancellationToken)
    {
        return await _contextService.RemapAsync(repositoryId, cancellationToken);
    }

    // coloca na fila a revisao: a IA ajusta o que ficou desatualizado sem refazer do zero
    [HttpPost("review")]
    public async Task<ActionResult<RepositoryContextResponse>> Review(
        int repositoryId, CancellationToken cancellationToken)
    {
        return await _contextService.RequestReviewAsync(repositoryId, cancellationToken);
    }
}
