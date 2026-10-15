using AgenteDocumentacao.Api.Dtos;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

[ApiController]
[Route("api/repositories")]
public class RepositoriesController : ControllerBase
{
    private readonly AppDbContext _db;

    public RepositoriesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RepositoryResponse>>> List(
        CancellationToken cancellationToken)
    {
        // o mapeamento roda em memoria: ToResponse nao e traduzivel pra SQL
        var repositories = await _db.Repositories
            .AsNoTracking()
            .Include(x => x.Settings)
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);

        return repositories.Select(ToResponse).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RepositoryResponse>> GetById(
        int id, CancellationToken cancellationToken)
    {
        var repository = await _db.Repositories
            .AsNoTracking()
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (repository is null)
            return NotFound();

        return ToResponse(repository);
    }

    [HttpPost]
    public async Task<ActionResult<RepositoryResponse>> Create(
        CreateRepositoryRequest request, CancellationToken cancellationToken)
    {
        var jaCadastrado = await _db.Repositories
            .AnyAsync(x => x.GitHubRepositoryId == request.GitHubRepositoryId, cancellationToken);

        if (jaCadastrado)
            return Conflict(new { error = "Repositorio ja cadastrado." });

        var repository = new Repository
        {
            GitHubRepositoryId = request.GitHubRepositoryId,
            Owner = request.Owner,
            Name = request.Name,
            FullName = $"{request.Owner}/{request.Name}",
            CreatedAt = DateTime.UtcNow,
            Settings = new RepositorySettings
            {
                Branch = string.IsNullOrWhiteSpace(request.Branch) ? "main" : request.Branch,
                IsActive = true,
                GitHubToken = request.GitHubToken,
                GitHubWebhookSecret = request.GitHubWebhookSecret,
                LocalRepositoryPath = request.LocalRepositoryPath,
                AiProvider = string.IsNullOrWhiteSpace(request.AiProvider) ? "claude-cli" : request.AiProvider,
                AiModel = request.AiModel,
                UpdatedAt = DateTime.UtcNow
            }
        };

        _db.Repositories.Add(repository);
        await _db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(
            nameof(GetById), new { id = repository.Id }, ToResponse(repository));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RepositoryResponse>> Update(
        int id, UpdateRepositoryRequest request, CancellationToken cancellationToken)
    {
        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (repository is null)
            return NotFound();

        var emUso = await _db.Repositories.AnyAsync(
            x => x.GitHubRepositoryId == request.GitHubRepositoryId && x.Id != id, cancellationToken);

        if (emUso)
            return Conflict(new { error = "Outro repositorio ja usa esse GitHubRepositoryId." });

        repository.GitHubRepositoryId = request.GitHubRepositoryId;
        repository.Owner = request.Owner;
        repository.Name = request.Name;
        repository.FullName = $"{request.Owner}/{request.Name}";

        await _db.SaveChangesAsync(cancellationToken);

        return ToResponse(repository);
    }

    /// <summary>Remove o repositorio e, por cascade, os commits e analises dele.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var repository = await _db.Repositories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (repository is null)
            return NotFound();

        _db.Repositories.Remove(repository);
        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    [HttpPut("{id:int}/settings")]
    public async Task<ActionResult<RepositorySettingsResponse>> UpdateSettings(
        int id, UpdateRepositorySettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await _db.RepositorySettings
            .FirstOrDefaultAsync(x => x.RepositoryId == id, cancellationToken);

        if (settings is null)
            return NotFound();

        settings.Branch = request.Branch;
        settings.IsActive = request.IsActive;
        settings.LocalRepositoryPath = request.LocalRepositoryPath;
        settings.AiProvider = request.AiProvider;
        settings.AiModel = request.AiModel;
        settings.UpdatedAt = DateTime.UtcNow;

        // segredo nulo mantem o que esta gravado; string vazia limpa
        if (request.GitHubToken is not null)
            settings.GitHubToken = request.GitHubToken.Length == 0 ? null : request.GitHubToken;

        if (request.GitHubWebhookSecret is not null)
            settings.GitHubWebhookSecret = request.GitHubWebhookSecret.Length == 0 ? null : request.GitHubWebhookSecret;

        await _db.SaveChangesAsync(cancellationToken);

        return ToSettingsResponse(settings);
    }

    private static RepositoryResponse ToResponse(Repository repository) =>
        new(repository.Id,
            repository.GitHubRepositoryId,
            repository.Owner,
            repository.Name,
            repository.FullName,
            repository.CreatedAt,
            repository.Settings == null ? null : ToSettingsResponse(repository.Settings));

    private static RepositorySettingsResponse ToSettingsResponse(RepositorySettings settings) =>
        new(settings.Branch,
            settings.IsActive,
            settings.GitHubToken != null,
            settings.GitHubWebhookSecret != null,
            settings.LocalRepositoryPath,
            settings.AiProvider,
            settings.AiModel,
            settings.UpdatedAt);
}
