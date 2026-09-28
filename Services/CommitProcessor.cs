using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.GitHub;

namespace AgenteDocumentacao.Services;

public interface ICommitProcessor
{
    Task ProcessarAsync(Commit commit, CancellationToken cancellationToken);
}

/// <summary>
/// Orquestra a analise de um commit: busca o diff, tria, analisa impacto e propoe documentacao.
/// </summary>
public sealed class CommitProcessor : ICommitProcessor
{
    private readonly IGitHubClient _github;
    private readonly ILogger<CommitProcessor> _logger;

    public CommitProcessor(IGitHubClient github, ILogger<CommitProcessor> logger)
    {
        _github = github;
        _logger = logger;
    }

    public async Task ProcessarAsync(Commit commit, CancellationToken cancellationToken)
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
