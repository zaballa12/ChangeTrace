using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.GitHub;

namespace AgenteDocumentacao.Services;

public interface ICommitAnalyzer
{
    Task AnalisarAsync(Commit commit, CancellationToken cancellationToken);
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

    public async Task AnalisarAsync(Commit commit, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processando commit {Sha}: {Message}",
            commit.CommitSha[..7], commit.Message);

        var detalhe = await _github.GetCommitAsync(commit.CommitSha, cancellationToken);

        if (detalhe is null)
        {
            _logger.LogWarning("Commit {Sha} nao encontrado no GitHub", commit.CommitSha[..7]);
            return;
        }

        // TODO fase 4: triar os arquivos antes de seguir com a analise
        foreach (var arquivo in detalhe.Files)
        {
            _logger.LogInformation("  {Status} {Arquivo} (+{Add} -{Del})",
                arquivo.Status, arquivo.Filename, arquivo.Additions, arquivo.Deletions);
        }
    }
}
