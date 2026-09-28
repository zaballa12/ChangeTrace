using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.GitHub;

namespace AgenteDocumentacao.Services;

public interface ICommitAnalyzer
{
    Task AnalyzeAsync(Commit commit, CancellationToken cancellationToken);
}

/// <summary>
/// Analisa um commit: busca o diff no GitHub, enriquece com IA e grava o resultado.
/// Nao mexe em status nem sabe que existe fila — isso e do CommitQueueWorker.
/// </summary>
public sealed class CommitAnalyzer : ICommitAnalyzer
{
    private readonly IGitHubClient _github;
    private readonly ILogger<CommitAnalyzer> _logger;

    public CommitAnalyzer(IGitHubClient github, ILogger<CommitAnalyzer> logger)
    {
        _github = github;
        _logger = logger;
    }

    public async Task AnalyzeAsync(Commit commit, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processando commit {Sha}: {Message}",
            commit.CommitSha[..7], commit.Message);

        if (commit.Repository is null)
        {
            throw new InvalidOperationException(
                $"Commit {commit.CommitSha} sem Repository carregado.");
        }

        var commitDetail = await _github.GetCommitAsync(
            commit.Repository, commit.CommitSha, cancellationToken);

        if (commitDetail is null)
        {
            _logger.LogWarning("Commit {Sha} nao encontrado no GitHub", commit.CommitSha[..7]);
            return;
        }

        // TODO fase 4: triar os arquivos antes de seguir com a analise
        foreach (var file in commitDetail.Files)
        {
            _logger.LogInformation("  {Status} {File} (+{Add} -{Del})",
                file.Status, file.Filename, file.Additions, file.Deletions);
        }
    }
}
