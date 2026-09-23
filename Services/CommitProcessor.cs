using AgenteDocumentacao.Domain.Entities;

namespace AgenteDocumentacao.Services;

public interface ICommitProcessor
{
    Task ProcessarAsync(CommitQueue commit, CancellationToken cancellationToken);
}

/// <summary>
/// Orquestra a analise de um commit: busca o diff, tria, analisa impacto e propoe documentacao.
/// </summary>
public sealed class CommitProcessor : ICommitProcessor
{
    private readonly ILogger<CommitProcessor> _logger;

    public CommitProcessor(ILogger<CommitProcessor> logger)
    {
        _logger = logger;
    }

    public Task ProcessarAsync(CommitQueue commit, CancellationToken cancellationToken)
    {
        // TODO fase 3+: buscar o diff, triar, analisar impacto e propor a documentacao
        _logger.LogInformation("Processando commit {Sha}: {Message}",
            commit.CommitSha[..7], commit.Message);

        return Task.CompletedTask;
    }
}
