using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>
/// Contexto da IA de um repositorio: resumo do sistema, modulos e instrucoes adicionais.
/// So HTTP: as regras ficam no RepositoryContextService e na entidade.
/// Regra violada (400) e contexto inexistente (404) viram resposta no AppExceptionHandler.
/// </summary>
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
}
