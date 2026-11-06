using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Releases;

public interface IReleaseCommitService
{
    /// <summary>
    /// Vincula a release os commits do intervalo entre a release anterior e a tag dela.
    /// Os que ainda nao estao no ChangeTrace entram ja vinculados, com newCommitStatus
    /// (Pending vai pra fila; NotAnalyzed na importacao do historico).
    /// </summary>
    /// <returns>Quantos commits ficaram na release.</returns>
    Task<int> LinkCommitsAsync(
        Repository repository, Release release, CommitStatus newCommitStatus, CancellationToken cancellationToken);

    /// <summary>
    /// Commits que entram numa release de tag tagName, terminando em headRef.
    /// Publicada: headRef e a propria tag. Rascunho (tag ainda nao existe): headRef e o target.
    /// </summary>
    Task<IReadOnlyList<GitHubCommitListItem>> FindCommitsAsync(
        Repository repository, string tagName, string headRef, CancellationToken cancellationToken);
}

/// <summary>
/// Regra de quais commits pertencem a cada release: o intervalo entre a tag da release
/// anterior e a tag dela (compare do GitHub, que entende merge e hotfix).
/// A release anterior vem das releases publicadas no GitHub, nao das cadastradas aqui:
/// assim a primeira release que chega no ChangeTrace tambem sai com o intervalo certo.
/// Regra de seguranca: um commit que ja esta numa release nunca muda de release.
/// </summary>
public sealed class ReleaseCommitService : IReleaseCommitService
{
    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly ILogger<ReleaseCommitService> _logger;

    public ReleaseCommitService(AppDbContext db, IGitHubClient github, ILogger<ReleaseCommitService> logger)
    {
        _db = db;
        _github = github;
        _logger = logger;
    }

    public async Task<int> LinkCommitsAsync(
        Repository repository, Release release, CommitStatus newCommitStatus, CancellationToken cancellationToken)
    {
        var candidates = await FindCommitsAsync(repository, release.TagName, release.TagName, cancellationToken);
        var linked = await LinkAsync(repository, release, candidates, newCommitStatus, cancellationToken);

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Release {Tag} de {Repository}: {Count} commit(s) vinculado(s)",
            release.TagName, repository.FullName, linked);

        return linked;
    }

    public async Task<IReadOnlyList<GitHubCommitListItem>> FindCommitsAsync(
        Repository repository, string tagName, string headRef, CancellationToken cancellationToken)
    {
        var previousTag = await FindPreviousReleaseTagAsync(repository, tagName, cancellationToken);

        if (previousTag != null)
        {
            var compared = await _github.CompareCommitsAsync(repository, previousTag, headRef, cancellationToken);

            if (compared != null)
            {
                _logger.LogInformation("Release {Tag}: intervalo desde {Previous}", tagName, previousTag);
                return compared;
            }
        }

        _logger.LogInformation("Release {Tag}: sem release anterior, usa os commits ja conhecidos", tagName);

        return await FindKnownCommitsAsync(repository, headRef, cancellationToken);
    }

    /// <summary>
    /// Tag da release publicada de maior versao que ainda e menor que a desta.
    /// Rascunhos do GitHub ficam de fora: a tag deles ainda nao existe.
    /// </summary>
    private async Task<string?> FindPreviousReleaseTagAsync(
        Repository repository, string tagName, CancellationToken cancellationToken)
    {
        var releases = await _github.ListReleasesAsync(repository, cancellationToken);

        string? previous = null;

        foreach (var release in releases)
        {
            if (release.Draft || release.TagName == tagName)
            {
                continue;
            }

            // so versoes menores: uma release antiga publicada depois nao pega o intervalo das novas
            if (ReleaseVersion.Compare(release.TagName, tagName) >= 0)
            {
                continue;
            }

            if (previous == null || ReleaseVersion.Compare(release.TagName, previous) > 0)
            {
                previous = release.TagName;
            }
        }

        return previous;
    }

    /// <summary>
    /// Primeira release do repositorio: commits ate headRef que ja estao no ChangeTrace
    /// (webhook e importacao do historico, que traz a branch inteira). Nao traz nada novo do GitHub.
    /// </summary>
    private async Task<IReadOnlyList<GitHubCommitListItem>> FindKnownCommitsAsync(
        Repository repository, string headRef, CancellationToken cancellationToken)
    {
        var oldest = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id)
            .MinAsync(x => (DateTime?)x.CommitTimestamp, cancellationToken);

        if (oldest == null)
        {
            return new List<GitHubCommitListItem>();
        }

        var headCommits = await _github.ListCommitsAsync(repository, headRef, oldest.Value, cancellationToken);

        var shas = headCommits.Select(x => x.Sha).ToList();
        var known = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && shas.Contains(x.CommitSha))
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        var knownCommits = new List<GitHubCommitListItem>();

        foreach (var commit in headCommits)
        {
            if (known.Contains(commit.Sha))
            {
                knownCommits.Add(commit);
            }
        }

        return knownCommits;
    }

    /// <summary>
    /// Os que ja estao no banco sem release ganham a release; os que ja tem release nao mudam;
    /// os que nao estao entram com newCommitStatus, ja vinculados. Merges sao ignorados.
    /// </summary>
    /// <returns>Quantos commits ficaram na release.</returns>
    private async Task<int> LinkAsync(
        Repository repository,
        Release release,
        IReadOnlyList<GitHubCommitListItem> candidates,
        CommitStatus newCommitStatus,
        CancellationToken cancellationToken)
    {
        var shas = candidates.Select(x => x.Sha).ToList();
        var existing = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && shas.Contains(x.CommitSha))
            .ToListAsync(cancellationToken);

        var existingBySha = new Dictionary<string, Commit>();

        foreach (var commit in existing)
        {
            existingBySha[commit.CommitSha] = commit;
        }

        var linked = 0;

        foreach (var candidate in candidates)
        {
            if (GitHubCommitMapper.IsMerge(candidate))
            {
                continue;
            }

            if (existingBySha.TryGetValue(candidate.Sha, out var commit))
            {
                // ja esta em outra release: nao muda
                if (commit.ReleaseId == null)
                {
                    commit.Release = release;
                    linked++;
                }

                continue;
            }

            var novo = GitHubCommitMapper.ToCommit(repository.Id, candidate, newCommitStatus);
            novo.Release = release;
            _db.Commits.Add(novo);
            linked++;
        }

        return linked;
    }
}
