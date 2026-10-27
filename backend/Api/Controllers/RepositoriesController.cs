using AgenteDocumentacao.Api.Dtos;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Domain.Enums;
using AgenteDocumentacao.Integrations.GitHub;
using AgenteDocumentacao.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

[ApiController]
[Route("api/repositories")]
public class RepositoriesController : ControllerBase
{
    private const string TokenObrigatorio =
        "Token do GitHub obrigatorio para provider de CLI: o ChangeTrace usa ele para clonar o repositorio.";

    private const string RepositorioInvalido =
        "Informe o repositório como dono/nome ou a URL do GitHub.";

    private const string RepositorioNaoEncontrado =
        "Repositório não encontrado no GitHub, ou o token não tem acesso a ele.";

    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly RepositoryMappingQueue _mappingQueue;

    public RepositoriesController(AppDbContext db, IGitHubClient github, RepositoryMappingQueue mappingQueue)
    {
        _db = db;
        _github = github;
        _mappingQueue = mappingQueue;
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
        var parsed = ParseRepository(request.Repository);

        if (parsed is null)
            return BadRequest(new { error = RepositorioInvalido });

        var aiProvider = request.AiProvider ?? AiProvider.ClaudeCli;

        if (aiProvider.IsCli() && string.IsNullOrWhiteSpace(request.GitHubToken))
            return BadRequest(new { error = TokenObrigatorio });

        // o GitHub confirma que o repositorio existe e devolve id, nome oficial e branch padrao
        var github = await _github.GetRepositoryAsync(
            parsed.Value.Owner, parsed.Value.Name, request.GitHubToken, cancellationToken);

        if (github is null)
            return BadRequest(new { error = RepositorioNaoEncontrado });

        var jaCadastrado = await _db.Repositories
            .AnyAsync(x => x.GitHubRepositoryId == github.Id, cancellationToken);

        if (jaCadastrado)
            return Conflict(new { error = "Repositório já cadastrado." });

        var repository = new Repository
        {
            GitHubRepositoryId = github.Id,
            Owner = github.Owner.Login,
            Name = github.Name,
            FullName = github.FullName,
            CreatedAt = DateTime.UtcNow,
            Settings = new RepositorySettings
            {
                Branch = string.IsNullOrWhiteSpace(request.Branch) ? github.DefaultBranch : request.Branch.Trim(),
                IsActive = true,
                GitHubToken = request.GitHubToken,
                GitHubWebhookSecret = request.GitHubWebhookSecret,
                AiProvider = aiProvider,
                AiModel = request.AiModel,
                UpdatedAt = DateTime.UtcNow
            },
            // vazio ate o mapeamento terminar; enquanto isso os commits esperam
            Context = new RepositoryContext { UpdatedAt = DateTime.UtcNow }
        };

        _db.Repositories.Add(repository);
        await _db.SaveChangesAsync(cancellationToken);

        _mappingQueue.Enqueue(repository.Id);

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

        var parsed = ParseRepository(request.Repository);

        if (parsed is null)
            return BadRequest(new { error = RepositorioInvalido });

        var github = await _github.GetRepositoryAsync(
            parsed.Value.Owner, parsed.Value.Name, repository.Settings?.GitHubToken, cancellationToken);

        if (github is null)
            return BadRequest(new { error = RepositorioNaoEncontrado });

        var emUso = await _db.Repositories.AnyAsync(
            x => x.GitHubRepositoryId == github.Id && x.Id != id, cancellationToken);

        if (emUso)
            return Conflict(new { error = "Outro cadastro já acompanha esse repositório." });

        repository.GitHubRepositoryId = github.Id;
        repository.Owner = github.Owner.Login;
        repository.Name = github.Name;
        repository.FullName = github.FullName;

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
        settings.AiProvider = request.AiProvider;
        settings.AiModel = request.AiModel;
        settings.UpdatedAt = DateTime.UtcNow;

        // segredo nulo mantem o que esta gravado; string vazia limpa
        if (request.GitHubToken is not null)
            settings.GitHubToken = request.GitHubToken.Length == 0 ? null : request.GitHubToken;

        if (request.GitHubWebhookSecret is not null)
            settings.GitHubWebhookSecret = request.GitHubWebhookSecret.Length == 0 ? null : request.GitHubWebhookSecret;

        // confere depois de aplicar: o token pode ter sido mantido, trocado ou limpo
        if (settings.AiProvider.IsCli() && string.IsNullOrWhiteSpace(settings.GitHubToken))
            return BadRequest(new { error = TokenObrigatorio });

        await _db.SaveChangesAsync(cancellationToken);

        return ToSettingsResponse(settings);
    }

    /// <summary>
    /// Separa dono e nome de "dono/nome" ou de uma URL do GitHub
    /// (https://github.com/dono/nome, com ou sem .git, ou de uma pagina interna do repositorio).
    /// </summary>
    private static (string Owner, string Name)? ParseRepository(string value)
    {
        var text = value.Trim();

        foreach (var prefix in new[] { "https://", "http://", "www.", "github.com/" })
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                text = text[prefix.Length..];
        }

        // github.com/dono/nome/tree/main tambem serve: so as duas primeiras partes importam
        var parts = text.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
            return null;

        var name = parts[1].EndsWith(".git", StringComparison.OrdinalIgnoreCase)
            ? parts[1][..^4]
            : parts[1];

        return name.Length == 0 ? null : (parts[0], name);
    }

    private static RepositoryResponse ToResponse(Repository repository) =>
        new(repository.Id,
            repository.GitHubRepositoryId,
            repository.Owner,
            repository.Name,
            repository.FullName,
            repository.CreatedAt,
            // a data no fim evita o navegador servir o icone antigo do cache
            repository.IconContent == null
                ? null
                : $"/api/repositories/{repository.Id}/icon?v={repository.IconUpdatedAt:yyyyMMddHHmmss}",
            repository.Settings == null ? null : ToSettingsResponse(repository.Settings));

    /// <summary>Token e secret em texto, pra tela de edicao mostrar e copiar.</summary>
    [HttpGet("{id:int}/secrets")]
    public async Task<ActionResult<RepositorySecretsResponse>> GetSecrets(
        int id, CancellationToken cancellationToken)
    {
        var secrets = await _db.RepositorySettings
            .AsNoTracking()
            .Where(x => x.RepositoryId == id)
            .Select(x => new RepositorySecretsResponse(x.GitHubToken, x.GitHubWebhookSecret))
            .FirstOrDefaultAsync(cancellationToken);

        if (secrets is null)
            return NotFound();

        return secrets;
    }

    private const long MaxIconBytes = 1024 * 1024;

    private static readonly string[] IconContentTypes = ["image/png", "image/jpeg", "image/webp"];

    /// <summary>Envia o icone do repositorio. Substitui o anterior.</summary>
    [HttpPost("{id:int}/icon")]
    public async Task<ActionResult<RepositoryResponse>> UploadIcon(
        int id, IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length == 0)
            return BadRequest(new { error = "Arquivo vazio." });

        if (file.Length > MaxIconBytes)
            return BadRequest(new { error = "O icone deve ter no maximo 1 MB." });

        if (!IconContentTypes.Contains(file.ContentType))
            return BadRequest(new { error = "Formato aceito: PNG, JPEG ou WebP." });

        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (repository is null)
            return NotFound();

        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, cancellationToken);

        repository.IconContent = buffer.ToArray();
        repository.IconContentType = file.ContentType;
        repository.IconUpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return ToResponse(repository);
    }

    [HttpGet("{id:int}/icon")]
    public async Task<IActionResult> GetIcon(int id, CancellationToken cancellationToken)
    {
        var icone = await _db.Repositories
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.IconContent, x.IconContentType })
            .FirstOrDefaultAsync(cancellationToken);

        if (icone?.IconContent is null)
            return NotFound();

        return File(icone.IconContent, icone.IconContentType ?? "application/octet-stream");
    }

    [HttpDelete("{id:int}/icon")]
    public async Task<IActionResult> DeleteIcon(int id, CancellationToken cancellationToken)
    {
        var repository = await _db.Repositories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (repository is null)
            return NotFound();

        repository.IconContent = null;
        repository.IconContentType = null;
        repository.IconUpdatedAt = null;

        await _db.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static RepositorySettingsResponse ToSettingsResponse(RepositorySettings settings) =>
        new(settings.Branch,
            settings.IsActive,
            settings.GitHubToken != null,
            settings.GitHubWebhookSecret != null,
            settings.AiProvider,
            settings.AiModel,
            settings.UpdatedAt);
}
