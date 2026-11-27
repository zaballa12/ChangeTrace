using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI;
using ChangeTrace.Api.Integrations.Git;
using ChangeTrace.Api.Integrations.GitHub;
using ChangeTrace.Api.Integrations.GitHub.Dtos;
using Microsoft.EntityFrameworkCore;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Services.Commits;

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
    private readonly AppDbContext _db;
    private readonly IGitHubClient _github;
    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly IGitWorkspace _gitWorkspace;
    private readonly ILogger<CommitAnalyzer> _logger;

    public CommitAnalyzer(
        AppDbContext db,
        IGitHubClient github,
        IAIProviderFactory aiProviderFactory,
        IGitWorkspace gitWorkspace,
        ILogger<CommitAnalyzer> logger)
    {
        _db = db;
        _github = github;
        _aiProviderFactory = aiProviderFactory;
        _gitWorkspace = gitWorkspace;
        _logger = logger;
    }

    public async Task AnalyzeAsync(Commit commit, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Processando commit {Sha}: {Message}",
            commit.CommitSha[..7], commit.Message);

        if (commit.Repository == null)
        {
            throw new InvalidOperationException(
                $"Commit {commit.CommitSha} sem Repository carregado.");
        }

        var commitDetail = await _github.GetCommitAsync(
            commit.Repository, commit.CommitSha, cancellationToken);

        if (commitDetail == null)
        {
            _logger.LogWarning("Commit {Sha} nao encontrado no GitHub", commit.CommitSha[..7]);
            return;
        }

        await SaveCommitDataAsync(commit, commitDetail, cancellationToken);

        if (commit.Repository.Settings == null)
        {
            throw new InvalidOperationException(
                $"Repositorio {commit.Repository.FullName} sem RepositorySettings.");
        }

        var settings = commit.Repository.Settings;

        var ai = _aiProviderFactory.Get(settings.AiProvider);

        // a IA tem que ler o codigo como ele era neste commit, nao como esta no clone
        string? codePath = null;
        if (settings.AiProvider.IsCli())
        {
            codePath = await _gitWorkspace.CheckoutAsync(
                commit.Repository, commit.CommitSha, GitWorkspace.CommitWorktree, cancellationToken);
        }

        var input = BuildInput(commit, commitDetail, codePath);
        var result = await ai.AnalyzeCommitAsync(input, cancellationToken);

        await SaveAnalysisAsync(commit, result, settings, cancellationToken);

        _logger.LogInformation(
            "Analise de {Sha}: {ChangeType} / {Criticality} / confianca={Confidence} / modulos={Modules}",
            commit.CommitSha[..7], result.ChangeType, result.Criticality,
            result.Confidence, string.Join(", ", result.Modules));

        _logger.LogInformation("Resumo: {Summary}", result.Summary);
    }

    private async Task SaveCommitDataAsync(
        Commit commit, CommitResponse commitDetail, CancellationToken cancellationToken)
    {
        commit.Additions = commitDetail.Stats?.Additions ?? 0;
        commit.Deletions = commitDetail.Stats?.Deletions ?? 0;
        commit.ChangedFilesCount = commitDetail.Files.Count;

        // reprocessar o commit regrava os arquivos em vez de duplicar
        await _db.CommitFiles
            .Where(x => x.CommitId == commit.Id)
            .ExecuteDeleteAsync(cancellationToken);

        _db.CommitFiles.AddRange(commitDetail.Files.Select(x => new CommitFile
        {
            CommitId = commit.Id,
            FileName = x.Filename,
            Status = x.Status,
            Additions = x.Additions,
            Deletions = x.Deletions,
            Changes = x.Changes,
            PreviousFileName = x.PreviousFilename
        }));

        await _db.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Commit {Sha}: {Files} arquivo(s), +{Add} -{Del}",
            commit.CommitSha[..7], commit.ChangedFilesCount, commit.Additions, commit.Deletions);
    }

    private async Task SaveAnalysisAsync(
        Commit commit, CommitAnalysisResult result, RepositorySettings settings, CancellationToken cancellationToken)
    {
        // reprocessar um commit substitui a analise anterior; o cascade leva os modulos junto
        var previous = await _db.CommitAnalyses
            .FirstOrDefaultAsync(x => x.CommitId == commit.Id, cancellationToken);

        if (previous != null)
        {
            _db.CommitAnalyses.Remove(previous);
        }

        _db.CommitAnalyses.Add(new CommitAnalysis
        {
            CommitId = commit.Id,
            Summary = result.Summary,
            ChangeType = result.ChangeType,
            Criticality = result.Criticality,
            UserChanges = result.UserChanges.ToList(),
            AttentionPoints = result.AttentionPoints.ToList(),
            Location = result.Location,
            ChangesDatabase = result.ChangesDatabase,
            ChangesApi = result.ChangesApi,
            AddsDependency = result.AddsDependency,
            ChangesConfig = result.ChangesConfig,
            HasTests = result.HasTests,
            ReviewEffort = Math.Clamp(result.ReviewEffort, 1, 5),
            Confidence = result.Confidence,
            Provider = settings.AiProvider,
            Model = settings.AiModel,
            AnalyzedAt = DateTime.UtcNow,
            Modules = result.Modules
                .Select(x => new CommitModule { ModuleName = x })
                .ToList()
        });

        // decisao de negocio vai pra linha do tempo; se o commit ja tem uma (reanalise),
        // fica a que esta la, que pode ter sido editada na tela
        if (!string.IsNullOrWhiteSpace(result.Decision))
        {
            var hasDecision = await _db.Decisions.AnyAsync(x => x.CommitId == commit.Id, cancellationToken);

            if (!hasDecision)
            {
                _db.Decisions.Add(new Decision
                {
                    RepositoryId = commit.RepositoryId,
                    CommitId = commit.Id,
                    DecidedAt = commit.CommitTimestamp,
                    Title = result.Decision,
                    Module = result.Modules.FirstOrDefault(),
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    private static CommitAnalysisInput BuildInput(Commit commit, CommitResponse commitDetail, string? codePath)
    {
        var repositoryContext = commit.Repository!.Context;

        return new CommitAnalysisInput
        {
            RepositoryId = commit.Repository.Id,
            RepositoryFullName = commit.Repository.FullName,
            SystemSummary = repositoryContext?.Summary,
            AdditionalInstructions = repositoryContext?.AdditionalInstructions,
            Modules = repositoryContext?.Modules
                .OrderBy(x => x.Name)
                .Select(x => new CommitAnalysisInputModule
                {
                    Name = x.Name,
                    Description = x.Description,
                    Paths = x.Paths
                })
                .ToList() ?? [],
            CodePath = codePath,
            CommitSha = commit.CommitSha,
            CommitMessage = commit.Message,
            AuthorName = commit.AuthorName,
            CommitTimestamp = commit.CommitTimestamp,
            Files = commitDetail.Files.Select(x => new CommitAnalysisInputFile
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
