using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli;

/// <summary>
/// Mapeamento inicial pelo Claude Code CLI: o subagent repository-mapper explora
/// o codigo e devolve o resumo do sistema e a lista de modulos.
/// </summary>
public sealed class ClaudeRepositoryMapper
{
    // explorar um repositorio grande leva bem mais que analisar um commit
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(30);

    private readonly ClaudeCliRunner _runner;

    public ClaudeRepositoryMapper(ClaudeCliRunner runner)
    {
        _runner = runner;
    }

    public async Task<RepositoryMappingResult> MapAsync(
        RepositoryMappingInput input, CancellationToken cancellationToken)
    {
        await ClaudeAgentInstaller.InstallAsync(
            RepositoryMapperAgent.Name, RepositoryMapperAgent.Definition, cancellationToken);

        var prompt = RepositoryMapperAgent.BuildPrompt(input.RepositoryFullName);

        return await _runner.RunAsync<RepositoryMappingResult>(prompt, input.CodePath, Timeout, cancellationToken);
    }
}
