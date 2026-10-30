using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.GitHub;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services;

public interface IHistoryImportService
{
    /// <summary>
    /// Coloca na fila de analise os commits dos ultimos meses da branch monitorada.
    /// So pode ser feito uma vez por repositorio.
    /// </summary>
    /// <exception cref="BusinessException">Periodo diferente de 3 ou 6 meses.</exception>
    /// <exception cref="ConflictException">Historico ja importado.</exception>
    Task<RepositoryResponse> ImportAsync(int repositoryId, int months, CancellationToken cancellationToken);
}

/// <summary>
/// Importacao do historico de commits pela API do GitHub. So lista e grava: a analise
/// de cada commit fica com o CommitQueueWorker, como os que chegam pelo webhook.
/// Roda na propria requisicao porque listar e gravar leva segundos.
/// </summary>
public sealed class HistoryImportService : IHistoryImportService
{
    private static readonly int[] PeriodosAceitos = { 3, 6 };

    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly ILogger<HistoryImportService> _logger;

    public HistoryImportService(AppDbContext db, IGitHubClient github, ILogger<HistoryImportService> logger)
    {
        _db = db;
        _github = github;
        _logger = logger;
    }

    public async Task<RepositoryResponse> ImportAsync(
        int repositoryId, int months, CancellationToken cancellationToken)
    {
        if (!PeriodosAceitos.Contains(months))
        {
            throw new BusinessException("O período deve ser de 3 ou 6 meses.");
        }

        var repository = await _db.Repositories
            .Include(x => x.Settings)
            .FirstOrDefaultAsync(x => x.Id == repositoryId, cancellationToken);

        if (repository == null || repository.Settings == null)
        {
            throw new NotFoundException($"Repositório {repositoryId} não encontrado.");
        }

        if (repository.HistoryImportedAt != null)
        {
            throw new ConflictException("O histórico deste repositório já foi importado.");
        }

        var since = DateTime.UtcNow.AddMonths(-months);

        var githubCommits = await _github.ListCommitsAsync(
            repository, repository.Settings.Branch, since, cancellationToken);

        // commits que ja estao no banco (vieram pelo webhook) nao entram de novo
        var receivedShas = githubCommits.Select(x => x.Sha).ToList();
        var existingShas = await _db.Commits
            .Where(x => x.RepositoryId == repository.Id && receivedShas.Contains(x.CommitSha))
            .Select(x => x.CommitSha)
            .ToListAsync(cancellationToken);

        var imported = 0;

        foreach (var githubCommit in githubCommits)
        {
            // merge so junta mudancas que ja sao analisadas nos commits que ele traz
            if (githubCommit.Parents.Count > 1)
            {
                continue;
            }

            if (existingShas.Contains(githubCommit.Sha))
            {
                continue;
            }

            var author = githubCommit.Commit.Author;

            var commit = new Commit
            {
                RepositoryId = repository.Id,
                CommitSha = githubCommit.Sha,
                Message = githubCommit.Commit.Message,
                CommitUrl = githubCommit.HtmlUrl,
                CreatedAt = DateTime.UtcNow
            };

            if (author != null)
            {
                commit.AuthorName = author.Name;
                commit.AuthorEmail = author.Email;
                commit.CommitTimestamp = author.Date.UtcDateTime;
            }

            _db.Commits.Add(commit);
            imported++;
        }

        repository.HistoryImportedAt = DateTime.UtcNow;
        repository.HistoryImportMonths = months;
        repository.HistoryImportedCommits = imported;

        // commits e marcacao de importado na mesma gravacao: ou entra tudo, ou nada
        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Historico de {Repository} ({Months} meses): {Count} commit(s) na fila",
            repository.FullName, months, imported);

        return RepositoryResponse.From(repository);
    }
}
