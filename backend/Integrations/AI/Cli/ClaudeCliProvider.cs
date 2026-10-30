using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli;

/// <summary>
/// Analisa o commit executando o Claude Code CLI instalado na maquina.
/// Roda dentro da copia do codigo no commit analisado, o que permite ao Claude
/// explorar o codigo pra buscar contexto por conta propria.
/// </summary>
public sealed class ClaudeCliProvider : IAIProvider
{
    public AiProvider Provider => AiProvider.ClaudeCli;

    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    private readonly ClaudeCliRunner _runner;

    public ClaudeCliProvider(ClaudeCliRunner runner)
    {
        _runner = runner;
    }

    public async Task<CommitAnalysisResult> AnalyzeAsync(CommitAnalysisInput context, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(context.CodePath))
        {
            throw new InvalidOperationException(
                "Pasta do codigo nao informada; o provider CLI precisa do repositorio preparado pelo GitWorkspace.");
        }

        // o subagent do repositorio carrega resumo, modulos e instrucoes; regrava se o contexto mudou
        await ClaudeAgentInstaller.InstallAsync(
            CommitAnalyzerAgent.Name(context.RepositoryId),
            CommitAnalyzerAgent.Build(context),
            cancellationToken);

        var prompt = ClaudeAnalysisPrompt.Build(context);

        return await _runner.RunAsync<CommitAnalysisResult>(prompt, context.CodePath, Timeout, cancellationToken);
    }
}
