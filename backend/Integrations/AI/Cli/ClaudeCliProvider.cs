using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI.Cli.Agents;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli;

/// <summary>
/// Fala com o Claude Code CLI instalado na maquina. Toda operacao segue o mesmo roteiro,
/// so muda o motivo:
///   1. grava o subagent da operacao ({Papel}Agent);
///   2. roda o CLI dentro da copia do codigo, com o pedido da execucao ({Papel}Prompt);
///   3. le a resposta no formato do {Operacao}Result.
/// </summary>
public sealed class ClaudeCliProvider : IAIProvider
{
    public AiProvider Provider => AiProvider.ClaudeCli;

    private static readonly TimeSpan CommitAnalysisTimeout = TimeSpan.FromMinutes(10);

    // explorar um repositorio grande leva bem mais que analisar um commit
    private static readonly TimeSpan RepositoryMappingTimeout = TimeSpan.FromMinutes(30);

    private readonly ClaudeCliRunner _runner;

    public ClaudeCliProvider(ClaudeCliRunner runner)
    {
        _runner = runner;
    }

    public async Task<CommitAnalysisResult> AnalyzeCommitAsync(
        CommitAnalysisInput input, CancellationToken cancellationToken)
    {
        return await RunAgentAsync<CommitAnalysisResult>(
            CommitAnalyzerAgent.Name(input),
            CommitAnalyzerAgent.Build(input),
            CommitAnalyzerPrompt.Build(input),
            input.CodePath,
            CommitAnalysisTimeout,
            cancellationToken);
    }

    public async Task<RepositoryMappingResult> MapRepositoryAsync(
        RepositoryMappingInput input, CancellationToken cancellationToken)
    {
        return await RunAgentAsync<RepositoryMappingResult>(
            RepositoryMapperAgent.Name(input),
            RepositoryMapperAgent.Build(input),
            RepositoryMapperPrompt.Build(input),
            input.CodePath,
            RepositoryMappingTimeout,
            cancellationToken);
    }

    /// <summary>O roteiro comum: grava o subagent, roda o CLI na pasta do codigo e le a resposta.</summary>
    private async Task<TResult> RunAgentAsync<TResult>(
        string agentName,
        string agentDefinition,
        string prompt,
        string? codePath,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codePath))
        {
            throw new InvalidOperationException(
                "Pasta do codigo nao informada; o provider CLI precisa do repositorio preparado pelo GitWorkspace.");
        }

        // grava so se mudou: o subagent de commit muda quando o contexto do repositorio e editado
        await ClaudeAgentInstaller.InstallAsync(agentName, agentDefinition, cancellationToken);

        return await _runner.RunAsync<TResult>(prompt, codePath, timeout, cancellationToken);
    }
}
