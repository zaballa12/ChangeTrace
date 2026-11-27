namespace ChangeTrace.Api.Domain.Enums;

// enums do modulo de repositorios. Acrescentar valor no fim e seguro; reordenar corrompe o que ja esta gravado

// motor de analise configurado no repositorio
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
    // providers de CLI leem o codigo do repositorio, clonado pelo ChangeTrace com o token do GitHub.
    // os de API recebem so o diff
    public static bool IsCli(this AiProvider provider) =>
        provider is AiProvider.ClaudeCli or AiProvider.CodexCli;
}

// situacao do mapeamento e da revisao do contexto. Funciona como a fila: o RepositoryMappingWorker pega os Pending
public enum MappingStatus
{
    Pending = 0,

    Running = 1,

    Done = 2,

    Failed = 3
}

// o que a revisao do contexto pode mudar
public enum ContextChangeType
{
    NewModule = 0,

    UpdateModule = 1,

    UpdateSummarySection = 2
}
