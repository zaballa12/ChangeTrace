using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI.Cli.Agents;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli;

public sealed class ClaudeCliProvider : IAIProvider
{
    public AiProvider Provider => AiProvider.ClaudeCli;

    private static readonly TimeSpan CommitAnalysisTimeout = TimeSpan.FromMinutes(10);

    // explorar um repositorio grande leva bem mais que analisar um commit
    private static readonly TimeSpan RepositoryMappingTimeout = TimeSpan.FromMinutes(30);

    // olha so o que mudou, mas ainda precisa confirmar no codigo
    private static readonly TimeSpan ContextReviewTimeout = TimeSpan.FromMinutes(20);

    private static readonly TimeSpan ReleaseContentTimeout = TimeSpan.FromMinutes(10);

    private readonly ClaudeCliRunner _runner;

    public ClaudeCliProvider(ClaudeCliRunner runner)
    {
        _runner = runner;
    }

    public async Task<CommitAnalysisResult> AnalyzeCommitAsync(
        CommitAnalysisInput input, CancellationToken cancellationToken)
    {
        var codePath = RequireCodePath(input.CodePath);
        var prompt = CommitAnalyzerPrompt.Build(input);

        return await _runner.RunAsync<CommitAnalysisResult>(
            prompt, codePath, CommitAnalysisTimeout, cancellationToken);
    }

    public async Task<RepositoryMappingResult> MapRepositoryAsync(
        RepositoryMappingInput input, CancellationToken cancellationToken)
    {
        var codePath = RequireCodePath(input.CodePath);
        var prompt = RepositoryMapperPrompt.Build(input);

        return await _runner.RunAsync<RepositoryMappingResult>(
            prompt, codePath, RepositoryMappingTimeout, cancellationToken);
    }

    public async Task<ContextReviewResult> ReviewContextAsync(
        ContextReviewInput input, CancellationToken cancellationToken)
    {
        var codePath = RequireCodePath(input.CodePath);
        var prompt = ContextReviewPrompt.Build(input);

        return await _runner.RunAsync<ContextReviewResult>(
            prompt, codePath, ContextReviewTimeout, cancellationToken);
    }

    public async Task<ReleaseContentResult> GenerateReleaseContentAsync(
        ReleaseContentInput input, CancellationToken cancellationToken)
    {
        // nao precisa do codigo: roda numa pasta vazia, sem disputar o repositorio com a analise de commits
        var emptyDirectory = Path.Combine(Path.GetTempPath(), "changetrace-release-content");
        Directory.CreateDirectory(emptyDirectory);

        var prompt = ReleaseContentPrompt.Build(input);

        return await _runner.RunAsync<ReleaseContentResult>(
            prompt, emptyDirectory, ReleaseContentTimeout, cancellationToken);
    }

    private static string RequireCodePath(string? codePath)
    {
        if (string.IsNullOrWhiteSpace(codePath))
        {
            throw new InvalidOperationException(
                "Pasta do codigo nao informada; o provider CLI precisa do repositorio preparado pelo GitWorkspace.");
        }

        return codePath;
    }
}
