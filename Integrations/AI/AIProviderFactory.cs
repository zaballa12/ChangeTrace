namespace AgenteDocumentacao.Integrations.AI;

public interface IAIProviderFactory
{
    /// <summary>Devolve o provider pelo nome gravado em RepositorySettings.AnalysisProvider.</summary>
    IAIProvider Get(string providerName);
}

public sealed class AIProviderFactory : IAIProviderFactory
{
    private readonly IReadOnlyDictionary<string, IAIProvider> _providers;

    public AIProviderFactory(IEnumerable<IAIProvider> providers)
    {
        _providers = providers.ToDictionary(x => x.Name, StringComparer.OrdinalIgnoreCase);
    }

    public IAIProvider Get(string providerName)
    {
        if (_providers.TryGetValue(providerName, out var provider))
            return provider;

        throw new InvalidOperationException(
            $"Provider de analise '{providerName}' nao encontrado. Disponiveis: {string.Join(", ", _providers.Keys)}.");
    }
}
