namespace AgenteDocumentacao.Domain.Enums;

/// <summary>
/// Motores de analise. Acrescentar valor no fim e seguro;
/// reordenar ou remover corrompe o que ja esta gravado.
/// </summary>
public enum AiProvider
{
    /// <summary>Claude Code CLI, executado como processo local.</summary>
    ClaudeCli = 0,

    /// <summary>Codex CLI, executado como processo local.</summary>
    CodexCli = 1,

    /// <summary>API da Anthropic.</summary>
    ClaudeApi = 2,

    /// <summary>API da OpenAI.</summary>
    OpenAiApi = 3,

    /// <summary>API do Gemini.</summary>
    GeminiApi = 4
}

public static class AiProviderExtensions
{
    /// <summary>
    /// Providers de CLI leem o codigo do repositorio, clonado pelo ChangeTrace com o token do GitHub.
    /// Os de API recebem so o diff.
    /// </summary>
    public static bool IsCli(this AiProvider provider) =>
        provider is AiProvider.ClaudeCli or AiProvider.CodexCli;
}
