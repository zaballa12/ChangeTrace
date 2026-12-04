using OpenAI.Embeddings;

namespace ChangeTrace.Api.Integrations.AI.Embeddings;

public interface IEmbeddingProvider
{
    // sem a chave configurada a busca por assunto fica desligada
    bool IsConfigured { get; }

    Task<IReadOnlyList<float[]>> GenerateAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken);
}

/// <summary>
/// Transforma texto em vetor pela OpenAI. Os vetores gravados no banco so se comparam com
/// vetores do mesmo modelo: trocar o modelo exige gerar todos de novo.
/// </summary>
public sealed class OpenAIEmbeddingProvider : IEmbeddingProvider
{
    private readonly EmbeddingClient? _client;

    public OpenAIEmbeddingProvider(IConfiguration configuration)
    {
        var apiKey = configuration["OpenAI:ApiKey"];

        if (!string.IsNullOrWhiteSpace(apiKey))
        {
            var model = configuration["OpenAI:EmbeddingModel"] ?? "text-embedding-3-small";
            _client = new EmbeddingClient(model, apiKey);
        }
    }

    public bool IsConfigured => _client != null;

    public async Task<IReadOnlyList<float[]>> GenerateAsync(
        IReadOnlyList<string> texts, CancellationToken cancellationToken)
    {
        if (_client == null)
        {
            throw new InvalidOperationException("Chave da OpenAI não configurada (OpenAI:ApiKey).");
        }

        OpenAIEmbeddingCollection result = await _client.GenerateEmbeddingsAsync(
            texts, cancellationToken: cancellationToken);

        // a resposta traz o indice de cada texto; ordena pra devolver na mesma ordem do pedido
        return result
            .OrderBy(x => x.Index)
            .Select(x => x.ToFloats().ToArray())
            .ToList();
    }
}
