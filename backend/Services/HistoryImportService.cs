using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services;

public interface IHistoryImportService
{
    /// <summary>Quantas releases publicadas o repositorio tem no GitHub, pra tela oferecer a importacao certa.</summary>
    Task<HistoryImportOptionsResponse> GetOptionsAsync(int repositoryId, CancellationToken cancellationToken);

    /// <summary>
    /// Importacao inicial: coloca na fila de analise o passado do repositorio. So pode ser feita uma vez.
    /// </summary>
    /// <exception cref="BusinessException">Pedido invalido, ou por versoes sem releases no GitHub.</exception>
    /// <exception cref="ConflictException">Ja importado.</exception>
    Task<RepositoryResponse> ImportAsync(
        int repositoryId, ImportHistoryRequest request, CancellationToken cancellationToken);
}

/// <summary>
/// Importacao inicial do repositorio. So lista e grava: a analise de cada commit fica com o
/// CommitQueueWorker, como os que chegam pelo webhook. Roda na propria requisicao: leva segundos.
///
/// Por versoes (o repositorio tem releases no GitHub): as ultimas N releases, cada uma completa
/// (intervalo entre ela e a anterior), mais o que veio depois da ultima, "em desenvolvimento".
/// O banco ja comeca coerente: nenhuma versao fica pela metade.
///
/// Por meses (sem releases no GitHub): os commits do periodo, todos "em desenvolvimento".
/// </summary>
public sealed class HistoryImportService : IHistoryImportService
{
    private static readonly int[] VersoesAceitas = { 3, 5, 10 };
    private static readonly int[] MesesAceitos = { 3, 6 };

    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly IReleaseSyncService _releaseSyncService;
    private readonly ILogger<HistoryImportService> _logger;

    public HistoryImportService(
        AppDbContext db,
        IGitHubClient github,
        IReleaseSyncService releaseSyncService,
        ILogger<HistoryImportService> logger)
    {
        _db = db;
        _github = github;
        _releaseSyncService = releaseSyncService;
        _logger = logger;
    }

    public async Task<HistoryImportOptionsResponse> GetOptionsAsync(
        int repositoryId, CancellationToken cancellationToken)
    {
        var repository = await FindRepositoryAsync(repositoryId, cancellationToken);
        var releases = await ListPublishedReleasesAsync(repository, cancellationToken);

        return new HistoryImportOptionsResponse(releases.Count);
    }

    public async Task<RepositoryResponse> ImportAsync(
        int repositoryId, ImportHistoryRequest request, CancellationToken cancellationToken)
    {
        var repository = await FindRepositoryAsync(repositoryId, cancellationToken);

        if (repository.HistoryImportedAt != null)
        {
            throw new ConflictException("A importação inicial deste repositório já foi feita.");
        }

        var commitsAntes = await CountCommitsAsync(repository, cancellationToken);

        if (request.Releases != null)
        {
            await ImportByReleasesAsync(repository, request.Releases.Value, cancellationToken);
        }
        else if (request.Months != null)
        {
            await ImportByMonthsAsync(repository, request.Months.Value, cancellationToken);
        }
        else
        {
            throw new BusinessException("Informe quantas versões ou quantos meses importar.");
        }

        var commitsDepois = await CountCommitsAsync(repository, cancellationToken);

        repository.HistoryImportedAt = DateTime.UtcNow;
        repository.HistoryImportedCommits = commitsDepois - commitsAntes;

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Importacao inicial de {Repository}: {Count} commit(s) na fila",
            repository.FullName, repository.HistoryImportedCommits);

        return RepositoryResponse.From(repository);
    }

    /// <summary>
    /// As ultimas N releases, da mais antiga pra mais nova, cada uma com os commits do intervalo dela
    /// (ReleaseSyncService, o mesmo caminho do webhook). Depois, o que veio depois da ultima release.
    /// Cada release e gravada na hora: se algo falhar no meio, da pra importar de novo sem duplicar.
    /// </summary>
    private async Task ImportByReleasesAsync(Repository repository, int versions, CancellationToken cancellationToken)
    {
        if (!VersoesAceitas.Contains(versions))
        {
            throw new BusinessException("Escolha as últimas 3, 5 ou 10 versões.");
        }

        var published = await ListPublishedReleasesAsync(repository, cancellationToken);

        if (published.Count == 0)
        {
            throw new BusinessException(
                "Este repositório não tem releases publicadas no GitHub. Importe pelos últimos meses.");
        }

        // da maior versao pra menor: as N primeiras sao as mais recentes
        var maisRecentes = published
            .OrderByDescending(x => x.TagName, Comparer<string>.Create(ReleaseVersion.Compare))
            .Take(versions)
            .ToList();

        // a mais antiga primeiro: cada uma pega so o intervalo dela
        maisRecentes.Reverse();

        foreach (var githubRelease in maisRecentes)
        {
            await _releaseSyncService.SavePublishedAsync(repository, githubRelease, cancellationToken);
        }

        var ultima = maisRecentes[maisRecentes.Count - 1];
        await ImportUnreleasedAsync(repository, ultima.TagName, cancellationToken);

        repository.HistoryImportReleases = maisRecentes.Count;
    }

    /// <summary>
    /// Commits da branch de desenvolvimento depois da ultima release: ainda nao lancados,
    /// entram sem release ("em desenvolvimento").
    /// </summary>
    private async Task ImportUnreleasedAsync(Repository repository, string lastTag, CancellationToken cancellationToken)
    {
        var branch = repository.Settings!.Branch;
        var commits = await _github.CompareCommitsAsync(repository, lastTag, branch, cancellationToken);

        if (commits == null)
        {
            _logger.LogWarning("Compare {Tag}...{Branch} de {Repository} nao encontrado; em desenvolvimento nao importado",
                lastTag, branch, repository.FullName);
            return;
        }

        await AddNewCommitsAsync(repository, commits, cancellationToken);
    }

    /// <summary>Sem releases no GitHub: os commits dos ultimos meses, todos "em desenvolvimento".</summary>
    private async Task ImportByMonthsAsync(Repository repository, int months, CancellationToken cancellationToken)
    {
        if (!MesesAceitos.Contains(months))
        {
            throw new BusinessException("O período deve ser de 3 ou 6 meses.");
        }

        var since = DateTime.UtcNow.AddMonths(-months);
        var commits = await _github.ListCommitsAsync(repository, repository.Settings!.Branch, since, cancellationToken);

        await AddNewCommitsAsync(repository, commits, cancellationToken);

        repository.HistoryImportMonths = months;
    }

    /// <summary>Grava como Pending os commits que ainda nao estao no banco. Merges sao ignorados.</summary>
    private async Task AddNewCommitsAsync(
        Repository repository, IReadOnlyList<GitHubCommitListItem> githubCommits, CancellationToken cancellationToken)
    {
        // commits que ja estao no banco (vieram pelo webhook ou por uma release) nao entram de novo
        var receivedShas = githubCommits.Select(x => x.Sha).ToList();
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && receivedShas.Contains(x.CommitSha))
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        foreach (var githubCommit in githubCommits)
        {
            if (GitHubCommitMapper.IsMerge(githubCommit))
            {
                continue;
            }

            if (existingShas.Contains(githubCommit.Sha))
            {
                continue;
            }

            _db.Commits.Add(GitHubCommitMapper.ToCommit(repository.Id, githubCommit));
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Releases publicadas no GitHub. Rascunhos de la ficam de fora.</summary>
    private async Task<List<GitHubReleaseResponse>> ListPublishedReleasesAsync(
        Repository repository, CancellationToken cancellationToken)
    {
        var releases = await _github.ListReleasesAsync(repository, cancellationToken);
        var published = new List<GitHubReleaseResponse>();

        foreach (var release in releases)
        {
            if (!release.Draft)
            {
                published.Add(release);
            }
        }

        return published;
    }

    private async Task<int> CountCommitsAsync(Repository repository, CancellationToken cancellationToken)
    {
        return await _db.Commits.CountAsync(x => x.RepositoryId == repository.Id, cancellationToken);
    }

    /// <exception cref="NotFoundException">Repositorio nao cadastrado.</exception>
    private async Task<Repository> FindRepositoryAsync(int repositoryId, CancellationToken cancellationToken)
    {
        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == repositoryId, cancellationToken);

        if (repository == null || repository.Settings == null)
        {
            throw new NotFoundException($"Repositório {repositoryId} não encontrado.");
        }

        return repository;
    }
}
