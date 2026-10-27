namespace AgenteDocumentacao.Integrations.AI.Cli;

/// <summary>
/// Grava subagents em ~/.claude/agents, onde o Claude Code os le.
/// O escopo e de usuario de proposito: nao suja o CLAUDE.md nem o .claude do repositorio analisado.
/// </summary>
public static class ClaudeAgentInstaller
{
    /// <summary>
    /// Grava a definicao se estiver faltando ou desatualizada.
    /// A versao valida e a gerada pelo ChangeTrace: o arquivo e so o meio de entregar isso ao CLI.
    /// </summary>
    public static async Task InstallAsync(string name, string definition, CancellationToken cancellationToken)
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "agents");

        var file = Path.Combine(directory, $"{name}.md");

        if (File.Exists(file) &&
            await File.ReadAllTextAsync(file, cancellationToken) == definition)
        {
            return;
        }

        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(file, definition, cancellationToken);
    }
}
