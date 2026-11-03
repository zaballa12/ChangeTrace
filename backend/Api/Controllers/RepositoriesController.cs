using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace ChangeTrace.Api.Api.Controllers;

/// <summary>
/// Cadastro de repositorios. So HTTP: as regras ficam no RepositoryService.
/// Regra violada (400), registro inexistente (404) e conflito (409) viram resposta no AppExceptionHandler.
/// </summary>
[ApiController]
[Route("api/repositories")]
public class RepositoriesController : ControllerBase
{
    private readonly IRepositoryService _repositoryService;
    private readonly IHistoryImportService _historyImportService;

    public RepositoriesController(IRepositoryService repositoryService, IHistoryImportService historyImportService)
    {
        _repositoryService = repositoryService;
        _historyImportService = historyImportService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RepositoryResponse>>> List(CancellationToken cancellationToken)
    {
        var repositories = await _repositoryService.ListAsync(cancellationToken);

        return Ok(repositories);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RepositoryResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        return await _repositoryService.GetAsync(id, cancellationToken);
    }

    [HttpPost]
    public async Task<ActionResult<RepositoryResponse>> Create(
        CreateRepositoryRequest request, CancellationToken cancellationToken)
    {
        var repository = await _repositoryService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = repository.Id }, repository);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RepositoryResponse>> Update(
        int id, UpdateRepositoryRequest request, CancellationToken cancellationToken)
    {
        return await _repositoryService.UpdateAsync(id, request, cancellationToken);
    }

    /// <summary>Remove o repositorio e, por cascade, os commits e analises dele.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _repositoryService.DeleteAsync(id, cancellationToken);

        return NoContent();
    }

    [HttpPut("{id:int}/settings")]
    public async Task<ActionResult<RepositorySettingsResponse>> UpdateSettings(
        int id, UpdateRepositorySettingsRequest request, CancellationToken cancellationToken)
    {
        return await _repositoryService.UpdateSettingsAsync(id, request, cancellationToken);
    }

    /// <summary>Quantas releases publicadas o repositorio tem no GitHub: decide como importar.</summary>
    [HttpGet("{id:int}/history-import/options")]
    public async Task<ActionResult<HistoryImportOptionsResponse>> GetHistoryImportOptions(
        int id, CancellationToken cancellationToken)
    {
        return await _historyImportService.GetOptionsAsync(id, cancellationToken);
    }

    /// <summary>
    /// Importacao inicial: as ultimas 3, 5 ou 10 versoes (com releases no GitHub)
    /// ou os commits dos ultimos 3 ou 6 meses (sem releases). So pode ser feita uma vez.
    /// </summary>
    [HttpPost("{id:int}/history-import")]
    public async Task<ActionResult<RepositoryResponse>> ImportHistory(
        int id, ImportHistoryRequest request, CancellationToken cancellationToken)
    {
        return await _historyImportService.ImportAsync(id, request, cancellationToken);
    }

    /// <summary>Token e secret em texto, pra tela de edicao mostrar e copiar.</summary>
    [HttpGet("{id:int}/secrets")]
    public async Task<ActionResult<RepositorySecretsResponse>> GetSecrets(
        int id, CancellationToken cancellationToken)
    {
        return await _repositoryService.GetSecretsAsync(id, cancellationToken);
    }

    /// <summary>Envia o icone do repositorio. Substitui o anterior.</summary>
    [HttpPost("{id:int}/icon")]
    public async Task<ActionResult<RepositoryResponse>> UploadIcon(
        int id, IFormFile file, CancellationToken cancellationToken)
    {
        using var content = file.OpenReadStream();

        return await _repositoryService.UploadIconAsync(
            id, content, file.Length, file.ContentType, cancellationToken);
    }

    [HttpGet("{id:int}/icon")]
    public async Task<IActionResult> GetIcon(int id, CancellationToken cancellationToken)
    {
        var icon = await _repositoryService.GetIconAsync(id, cancellationToken);

        return File(icon.Content, icon.ContentType);
    }

    [HttpDelete("{id:int}/icon")]
    public async Task<IActionResult> DeleteIcon(int id, CancellationToken cancellationToken)
    {
        await _repositoryService.DeleteIconAsync(id, cancellationToken);

        return NoContent();
    }
}
