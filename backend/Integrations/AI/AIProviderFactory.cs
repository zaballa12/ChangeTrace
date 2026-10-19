using AgenteDocumentacao.Domain.Enums;

namespace AgenteDocumentacao.Integrations.AI;

public interface IAIProviderFactory
{
    /// <summary>Devolve o provider configurado em RepositorySettings.AiProvider.</summary>
    IAIProvider Get(AiProvider provider);
}

public sealed class AIProviderFactory : IAIProviderFactory
{
    private readonly IReadOnlyDictionary<AiProvider, IAIProvider> _providers;

    public AIProviderFactory(IEnumerable<IAIProvider> providers)
    {
        _providers = providers.ToDictionary(x => x.Provider);
    }

    public IAIProvider Get(AiProvider provider)
    {
        if (_providers.TryGetValue(provider, out var implementacao))
            return implementacao;

        throw new InvalidOperationException(
            $"Provider de analise '{provider}' nao implementado. Disponiveis: {string.Join(", ", _providers.Keys)}.");
    }
}
