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
        // rascunho: a tag ainda nao existe, o intervalo vai ate a ponta do target
        var headRef = release.TagName;

        if (release.Status == ReleaseStatus.Draft && release.Target != null)
        {
            headRef = release.Target;
        }

        var candidates = await FindCommitsAsync(repository, release.TagName, headRef, cancellationToken);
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

        // commits soltos, pra reconhecer cherry-pick; so carrega se aparecer um sha desconhecido
        List<Commit>? loose = null;
        var linked = 0;

        foreach (var candidate in candidates)
        {
            if (candidate.IsMerge())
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

            if (loose == null)
            {
                loose = await _db.Commits
                    .Where(x => x.RepositoryId == repository.Id && x.ReleaseId == null)
                    .ToListAsync(cancellationToken);
            }

            // cherry-pick: e a mesma mudanca que ja esta solta com outro sha (o original).
            // Vincula o original, em vez de criar um segundo commit pra mesma coisa
            var original = FindCherryPickOriginal(loose, candidate);

            if (original != null)
            {
                original.Release = release;
                linked++;
                continue;
            }

            var novo = new Commit
            {
                RepositoryId = repository.Id,
                Status = newCommitStatus,
                CommitSha = candidate.Sha,
                Message = candidate.Commit.Message,
                Tickets = CommitTickets.Extract(candidate.Commit.Message),
                CommitUrl = candidate.HtmlUrl,
                CreatedAt = DateTime.UtcNow,
                Release = release
            };

            var author = candidate.Commit.Author;

            if (author != null)
            {
                novo.AuthorName = author.Name;
                novo.AuthorEmail = author.Email;
                novo.CommitTimestamp = author.Date.UtcDateTime;
            }

            _db.Commits.Add(novo);
            linked++;
        }

        return linked;
    }

    // o cherry-pick muda o sha, mas mantem a mensagem e a data de autoria do commit original
    private static Commit? FindCherryPickOriginal(List<Commit> loose, GitHubCommitListItem candidate)
    {
        var author = candidate.Commit.Author;

        if (author == null)
        {
            return null;
        }

        var title = FirstLine(candidate.Commit.Message);
        var authoredAt = author.Date.UtcDateTime;

        foreach (var commit in loose)
        {
            // Release preenchida: ja foi vinculado nesta mesma rodada
            if (commit.Release == null
                && commit.CommitTimestamp == authoredAt
                && FirstLine(commit.Message) == title)
            {
                return commit;
            }
        }

        return null;
    }

    private static string FirstLine(string message)
    {
        return message.Split('\n')[0].Trim();
    }
}
