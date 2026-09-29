using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.AI;
using AgenteDocumentacao.Integrations.GitHub;
using AgenteDocumentacao.Integrations.GitHub.Dtos;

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
    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly ILogger<CommitAnalyzer> _logger;

    public CommitAnalyzer(
        IGitHubClient github,
        IAIProviderFactory aiProviderFactory,
        ILogger<CommitAnalyzer> logger)
    {
        _github = github;
        _aiProviderFactory = aiProviderFactory;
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

        var context = BuildContext(commit, commitDetail);

        if (commit.Repository.Settings is null)
        {
            throw new InvalidOperationException(
                $"Repositorio {commit.Repository.FullName} sem RepositorySettings.");
        }

        var provider = _aiProviderFactory.Get(commit.Repository.Settings.AnalysisProvider);
        var result = await provider.AnalyzeAsync(context, cancellationToken);

        // TODO: persistir o resultado em CommitAnalysis
        _logger.LogInformation(
            "Analise de {Sha}: {ChangeType} / {Criticality} / breaking={Breaking} / confianca={Confidence} / modulos={Modules}",
            commit.CommitSha[..7], result.ChangeType, result.Criticality,
            result.IsBreakingChange, result.Confidence, string.Join(", ", result.Modules));

        _logger.LogInformation("Resumo: {Summary}", result.Summary);
    }

    private static AIContext BuildContext(Commit commit, CommitResponse commitDetail)
    {
        return new AIContext
        {
            RepositoryFullName = commit.Repository!.FullName,
            RepositoryLocalPath = commit.Repository.Settings?.LocalRepositoryPath,
            CommitSha = commit.CommitSha,
            CommitMessage = commit.Message,
            AuthorName = commit.AuthorName,
            CommitTimestamp = commit.CommitTimestamp,
            Files = commitDetail.Files.Select(x => new AIContextFile
            {
                FileName = x.Filename,
                Status = x.Status,
                Additions = x.Additions,
                Deletions = x.Deletions,
                Patch = x.Patch
            }).ToList()
        };
    }
}
