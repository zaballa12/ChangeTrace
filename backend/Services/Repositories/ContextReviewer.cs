using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.AI;
using ChangeTrace.Api.Integrations.AI.Contracts;
using ChangeTrace.Api.Services.Commits;

namespace ChangeTrace.Api.Services.Repositories;

public interface IContextReviewer
{
    Task ReviewAsync(Repository repository, string codePath, CancellationToken cancellationToken);
}

// revisao do contexto: a IA le o codigo atual da branch e propoe ajustes pontuais no resumo
// e nos modulos. Os commits feitos desde a ultima revisao vao como pista de onde olhar.
// A gravacao, com as regras do que vale, passa pelo RepositoryContextService
public sealed class ContextReviewer : IContextReviewer
{
    // historico importado pode ter centenas de commits: os mais recentes bastam como pista
    private const int MaxCommits = 100;

    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly IRepositoryContextService _contextService;
    private readonly ICommitService _commitService;
    private readonly ILogger<ContextReviewer> _logger;

    public ContextReviewer(
        IAIProviderFactory aiProviderFactory,
        IRepositoryContextService contextService,
        ICommitService commitService,
        ILogger<ContextReviewer> logger)
    {
        _aiProviderFactory = aiProviderFactory;
        _contextService = contextService;
        _commitService = commitService;
        _logger = logger;
    }

    public async Task ReviewAsync(Repository repository, string codePath, CancellationToken cancellationToken)
    {
        if (repository.Settings == null)
        {
            throw new InvalidOperationException($"Repositorio {repository.FullName} sem RepositorySettings.");
        }

        // o que chegar durante a revisao entra na proxima
        var startedAt = DateTime.UtcNow;

        var context = await _contextService.GetAsync(repository.Id, cancellationToken);

        var analyses = await _commitService.ListAnalysesSinceAsync(
            repository.Id, context.ReviewedAt, MaxCommits, cancellationToken);

        var input = new ContextReviewInput
        {
            RepositoryId = repository.Id,
            RepositoryFullName = repository.FullName,
            CodePath = codePath,
            SystemSummary = context.Summary,
            Modules = context.Modules
                .Select(x => new CommitAnalysisInputModule
                {
                    Name = x.Name,
                    Description = x.Description,
                    Paths = x.Paths ?? []
                })
                .ToList(),
            Commits = analyses
                .Select(x => new ContextReviewInputCommit
                {
                    CommitSha = x.Commit!.CommitSha,
                    Summary = x.Summary,
                    Modules = x.Modules.Select(m => m.ModuleName).ToList()
                })
                .ToList()
        };

        _logger.LogInformation("Revisando o contexto de {Repository} com {Count} commit(s) de pista",
            repository.FullName, input.Commits.Count);

        var ai = _aiProviderFactory.Get(repository.Settings.AiProvider);
        var result = await ai.ReviewContextAsync(input, cancellationToken);

        var applied = await _contextService.ApplyReviewAsync(
            repository.Id, result, codePath, startedAt, cancellationToken);

        _logger.LogInformation("Contexto de {Repository} revisado: {Applied} de {Proposed} ajuste(s) aplicado(s)",
            repository.FullName, applied, result.Changes.Count);
    }
}
