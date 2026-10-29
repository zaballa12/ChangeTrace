using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services;

/// <summary>Imagem do icone do repositorio, como esta gravada.</summary>
public sealed record RepositoryIcon(byte[] Content, string ContentType);

public interface IRepositoryService
{
    Task<IReadOnlyList<RepositoryResponse>> ListAsync(CancellationToken cancellationToken);

    Task<RepositoryResponse> GetAsync(int id, CancellationToken cancellationToken);

    /// <summary>Cadastra o repositorio, confirmando no GitHub, e coloca ele na fila de mapeamento.</summary>
    Task<RepositoryResponse> CreateAsync(CreateRepositoryRequest request, CancellationToken cancellationToken);

    /// <summary>Troca o repositorio do GitHub acompanhado por este cadastro.</summary>
    Task<RepositoryResponse> UpdateAsync(int id, UpdateRepositoryRequest request, CancellationToken cancellationToken);

    /// <summary>Remove o repositorio e, por cascade, os commits e analises dele.</summary>
    Task DeleteAsync(int id, CancellationToken cancellationToken);

    Task<RepositorySettingsResponse> UpdateSettingsAsync(
        int id, UpdateRepositorySettingsRequest request, CancellationToken cancellationToken);

    /// <summary>Token e secret em texto, pra tela de edicao mostrar e copiar.</summary>
    Task<RepositorySecretsResponse> GetSecretsAsync(int id, CancellationToken cancellationToken);

    /// <summary>Secret do webhook do repositorio do GitHub, ou null se nao houver cadastro ou secret.</summary>
    Task<string?> GetWebhookSecretAsync(long gitHubRepositoryId, CancellationToken cancellationToken);

    /// <summary>Grava o icone do repositorio, substituindo o anterior.</summary>
    Task<RepositoryResponse> UploadIconAsync(
        int id, Stream content, long length, string contentType, CancellationToken cancellationToken);

    Task<RepositoryIcon> GetIconAsync(int id, CancellationToken cancellationToken);

    Task DeleteIconAsync(int id, CancellationToken cancellationToken);
}

/// <summary>
/// Regras e gravacoes do cadastro de repositorios: dados do GitHub, configuracao, segredos e icone.
/// </summary>
public sealed class RepositoryService : IRepositoryService
{
    private const string TokenObrigatorio =
        "Token do GitHub obrigatório para provider de CLI: o ChangeTrace usa ele para clonar o repositório.";

    private const string RepositorioInvalido =
        "Informe o repositório como dono/nome ou a URL do GitHub.";

    private const string RepositorioNaoEncontrado =
        "Repositório não encontrado no GitHub, ou o token não tem acesso a ele.";

    private const long MaxIconBytes = 1024 * 1024;

    private static readonly string[] IconContentTypes = { "image/png", "image/jpeg", "image/webp" };

    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly RepositoryMappingQueue _mappingQueue;

    public RepositoryService(AppDbContext db, IGitHubClient github, RepositoryMappingQueue mappingQueue)
    {
        _db = db;
        _github = github;
        _mappingQueue = mappingQueue;
    }

    public async Task<IReadOnlyList<RepositoryResponse>> ListAsync(CancellationToken cancellationToken)
    {
        var repositories = await _db.Repositories
            .AsNoTracking()
            .Include(x => x.Settings)
            .OrderBy(x => x.FullName)
            .ToListAsync(cancellationToken);

        var response = new List<RepositoryResponse>();

        foreach (var repository in repositories)
        {
            response.Add(RepositoryResponse.From(repository));
        }

        return response;
    }

    public async Task<RepositoryResponse> GetAsync(int id, CancellationToken cancellationToken)
    {
        var repository = await FindAsync(id, tracking: false, cancellationToken);

        return RepositoryResponse.From(repository);
    }

    public async Task<RepositoryResponse> CreateAsync(
        CreateRepositoryRequest request, CancellationToken cancellationToken)
    {
        var aiProvider = AiProvider.ClaudeCli;

        if (request.AiProvider != null)
        {
            aiProvider = request.AiProvider.Value;
        }

        if (aiProvider.IsCli() && string.IsNullOrWhiteSpace(request.GitHubToken))
        {
            throw new BusinessException(TokenObrigatorio);
        }

        var github = await FindOnGitHubAsync(request.Repository, request.GitHubToken, cancellationToken);

        var jaCadastrado = await _db.Repositories
            .AnyAsync(x => x.GitHubRepositoryId == github.Id, cancellationToken);

        if (jaCadastrado)
        {
            throw new ConflictException("Repositório já cadastrado.");
        }

        var branch = github.DefaultBranch;

        if (!string.IsNullOrWhiteSpace(request.Branch))
        {
            branch = request.Branch;
        }

        var repository = new Repository
        {
            GitHubRepositoryId = github.Id,
            Owner = github.Owner.Login,
            Name = github.Name,
            FullName = github.FullName,
            CreatedAt = DateTime.UtcNow,
            Settings = new RepositorySettings
            {
                Branch = branch,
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

        // so enfileira depois de gravar: o worker precisa encontrar o repositorio no banco
        _mappingQueue.Enqueue(repository.Id);

        return RepositoryResponse.From(repository);
    }

    public async Task<RepositoryResponse> UpdateAsync(
        int id, UpdateRepositoryRequest request, CancellationToken cancellationToken)
    {
        var repository = await FindAsync(id, tracking: true, cancellationToken);

        string? token = null;

        if (repository.Settings != null)
        {
            token = repository.Settings.GitHubToken;
        }

        var github = await FindOnGitHubAsync(request.Repository, token, cancellationToken);

        var emUso = await _db.Repositories
            .AnyAsync(x => x.GitHubRepositoryId == github.Id && x.Id != id, cancellationToken);

        if (emUso)
        {
            throw new ConflictException("Outro cadastro já acompanha esse repositório.");
        }

        repository.GitHubRepositoryId = github.Id;
        repository.Owner = github.Owner.Login;
        repository.Name = github.Name;
        repository.FullName = github.FullName;

        await _db.SaveChangesAsync(cancellationToken);

        return RepositoryResponse.From(repository);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var repository = await FindAsync(id, tracking: true, cancellationToken);

        _db.Repositories.Remove(repository);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepositorySettingsResponse> UpdateSettingsAsync(
        int id, UpdateRepositorySettingsRequest request, CancellationToken cancellationToken)
    {
        var settings = await FindSettingsAsync(id, tracking: true, cancellationToken);

        settings.Branch = request.Branch;
        settings.IsActive = request.IsActive;
        settings.AiProvider = request.AiProvider;
        settings.AiModel = request.AiModel;
        settings.UpdatedAt = DateTime.UtcNow;

        // segredo nulo mantem o que esta gravado; string vazia limpa (o interceptor grava como null)
        if (request.GitHubToken != null)
        {
            settings.GitHubToken = request.GitHubToken;
        }

        if (request.GitHubWebhookSecret != null)
        {
            settings.GitHubWebhookSecret = request.GitHubWebhookSecret;
        }

        // confere depois de aplicar: o token pode ter sido mantido, trocado ou limpo
        if (settings.AiProvider.IsCli() && string.IsNullOrWhiteSpace(settings.GitHubToken))
        {
            throw new BusinessException(TokenObrigatorio);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return RepositorySettingsResponse.From(settings);
    }

    public async Task<RepositorySecretsResponse> GetSecretsAsync(int id, CancellationToken cancellationToken)
    {
        var settings = await FindSettingsAsync(id, tracking: false, cancellationToken);

        return RepositorySecretsResponse.From(settings);
    }

    public async Task<string?> GetWebhookSecretAsync(long gitHubRepositoryId, CancellationToken cancellationToken)
    {
        return await _db.RepositorySettings
            .AsNoTracking()
            .Where(x => x.Repository!.GitHubRepositoryId == gitHubRepositoryId)
            .Select(x => x.GitHubWebhookSecret)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<RepositoryResponse> UploadIconAsync(
        int id, Stream content, long length, string contentType, CancellationToken cancellationToken)
    {
        if (length == 0)
        {
            throw new BusinessException("Arquivo vazio.");
        }

        if (length > MaxIconBytes)
        {
            throw new BusinessException("O ícone deve ter no máximo 1 MB.");
        }

        if (!IconContentTypes.Contains(contentType))
        {
            throw new BusinessException("Formato aceito: PNG, JPEG ou WebP.");
        }

        var repository = await FindAsync(id, tracking: true, cancellationToken);

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);

        repository.IconContent = buffer.ToArray();
        repository.IconContentType = contentType;
        repository.IconUpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return RepositoryResponse.From(repository);
    }

    public async Task<RepositoryIcon> GetIconAsync(int id, CancellationToken cancellationToken)
    {
        // so as colunas do icone: o resto do repositorio nao interessa aqui
        var icon = await _db.Repositories
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new { x.IconContent, x.IconContentType })
            .FirstOrDefaultAsync(cancellationToken);

        if (icon == null || icon.IconContent == null)
        {
            throw new NotFoundException($"Repositório {id} sem ícone.");
        }

        var contentType = "application/octet-stream";

        if (icon.IconContentType != null)
        {
            contentType = icon.IconContentType;
        }

        return new RepositoryIcon(icon.IconContent, contentType);
    }

    public async Task DeleteIconAsync(int id, CancellationToken cancellationToken)
    {
        var repository = await FindAsync(id, tracking: true, cancellationToken);

        repository.IconContent = null;
        repository.IconContentType = null;
        repository.IconUpdatedAt = null;

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <param name="tracking">false pra so leitura: o EF nao acompanha mudancas.</param>
    /// <exception cref="NotFoundException">Repositorio nao cadastrado.</exception>
    private async Task<Repository> FindAsync(int id, bool tracking, CancellationToken cancellationToken)
    {
        var query = _db.Repositories.Include(x => x.Settings).AsQueryable();

        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        var repository = await query.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (repository == null)
        {
            throw new NotFoundException($"Repositório {id} não encontrado.");
        }

        return repository;
    }

    /// <exception cref="NotFoundException">Repositorio sem configuracao.</exception>
    private async Task<RepositorySettings> FindSettingsAsync(
        int repositoryId, bool tracking, CancellationToken cancellationToken)
    {
        var query = _db.RepositorySettings.AsQueryable();

        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        var settings = await query.FirstOrDefaultAsync(x => x.RepositoryId == repositoryId, cancellationToken);

        if (settings == null)
        {
            throw new NotFoundException($"Configuração do repositório {repositoryId} não encontrada.");
        }

        return settings;
    }

    /// <summary>
    /// Confirma no GitHub que o repositorio existe e que o token tem acesso.
    /// Devolve id, nome oficial e branch padrao.
    /// </summary>
    /// <exception cref="BusinessException">Texto invalido, ou repositorio inexistente ou sem acesso.</exception>
    private async Task<GitHubRepositoryResponse> FindOnGitHubAsync(
        string value, string? token, CancellationToken cancellationToken)
    {
        var parsed = ParseRepository(value);

        if (parsed == null)
        {
            throw new BusinessException(RepositorioInvalido);
        }

        var github = await _github.GetRepositoryAsync(parsed.Owner, parsed.Name, token, cancellationToken);

        if (github == null)
        {
            throw new BusinessException(RepositorioNaoEncontrado);
        }

        return github;
    }

    /// <summary>
    /// Separa dono e nome de "dono/nome" ou de uma URL do GitHub
    /// (https://github.com/dono/nome, com ou sem .git, ou de uma pagina interna do repositorio).
    /// Devolve null se o texto nao tiver dono e nome.
    /// </summary>
    private static GitHubRepositoryName? ParseRepository(string value)
    {
        var text = value.Trim();
        var prefixes = new[] { "https://", "http://", "www.", "github.com/" };

        foreach (var prefix in prefixes)
        {
            if (text.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                text = text.Substring(prefix.Length);
            }
        }

        // github.com/dono/nome/tree/main tambem serve: so as duas primeiras partes importam
        var parts = text.Split('/', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
        {
            return null;
        }

        var owner = parts[0];
        var name = parts[1];

        if (name.EndsWith(".git", StringComparison.OrdinalIgnoreCase))
        {
            name = name.Substring(0, name.Length - ".git".Length);
        }

        if (name.Length == 0)
        {
            return null;
        }

        return new GitHubRepositoryName(owner, name);
    }

    private sealed record GitHubRepositoryName(string Owner, string Name);
}
