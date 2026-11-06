namespace ChangeTrace.Api.Domain.Enums;

/// <summary>
/// Motores de analise. Acrescentar valor no fim e seguro;
/// reordenar ou remover corrompe o que ja esta gravado.
/// </summary>
public enum AiProvider
{
    ClaudeCli = 0,

    CodexCli = 1,

    ClaudeApi = 2,

    OpenAiApi = 3,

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
