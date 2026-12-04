using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.AI.Embeddings;
using ChangeTrace.Api.Services.Commits;
using ChangeTrace.Api.Services.Decisions;
using Pgvector;

namespace ChangeTrace.Api.Services.History;

public interface IHistoryEmbeddingService
{
    Task<int> GenerateAsync(CancellationToken cancellationToken);
}

/// <summary>
/// Vetores da busca por assunto no historico. Analise ou decisao sem vetor esta pendente:
/// cobre a analise nova, a reanalise (que cria outra analise), a decisao editada (que perde o
/// vetor) e os registros antigos. Se a OpenAI falhar, continua pendente e vai na proxima.
/// </summary>
public sealed class HistoryEmbeddingService : IHistoryEmbeddingService
{
    // ~300 tokens por texto: um lote fica bem abaixo do limite por minuto do nivel gratis
    private const int BatchSize = 50;
    private const int MaxMessageLength = 1000;

    private readonly AppDbContext _db;
    private readonly ICommitService _commitService;
    private readonly IDecisionService _decisionService;
    private readonly IEmbeddingProvider _embeddingProvider;

    public HistoryEmbeddingService(
        AppDbContext db,
        ICommitService commitService,
        IDecisionService decisionService,
        IEmbeddingProvider embeddingProvider)
    {
        _db = db;
        _commitService = commitService;
        _decisionService = decisionService;
        _embeddingProvider = embeddingProvider;
    }

    // um lote de analises e um de decisoes; devolve quantos vetores gerou
    public async Task<int> GenerateAsync(CancellationToken cancellationToken)
    {
        var analyses = await _commitService.ListAnalysesWithoutEmbeddingAsync(BatchSize, cancellationToken);
        var decisions = await _decisionService.ListWithoutEmbeddingAsync(BatchSize, cancellationToken);

        if (analyses.Count == 0 && decisions.Count == 0)
        {
            return 0;
        }

        var texts = analyses.Select(BuildText).Concat(decisions.Select(BuildText)).ToList();
        var vectors = await _embeddingProvider.GenerateAsync(texts, cancellationToken);

        for (var i = 0; i < analyses.Count; i++)
        {
            analyses[i].Embedding = new Vector(vectors[i]);
        }

        for (var i = 0; i < decisions.Count; i++)
        {
            decisions[i].Embedding = new Vector(vectors[analyses.Count + i]);
        }

        await _db.SaveChangesAsync(cancellationToken);

        return texts.Count;
    }

    // so o que diz do que o commit trata. Detalhe tecnico (classe, tabela) puxaria o vetor
    // pra codigo; criticidade e indicadores viram filtro na busca, nao texto
    private static string BuildText(CommitAnalysis analysis)
    {
        var lines = new List<string>();

        if (analysis.Modules.Count > 0)
        {
            lines.Add("Módulo: " + string.Join(", ", analysis.Modules.Select(x => x.ModuleName)));
        }

        lines.Add("Tipo: " + analysis.ChangeType);

        var message = analysis.Commit?.Message;

        if (!string.IsNullOrWhiteSpace(message))
        {
            if (message.Length > MaxMessageLength)
            {
                message = message.Substring(0, MaxMessageLength);
            }

            lines.Add("Mensagem: " + message);
        }

        lines.Add("Resumo: " + analysis.Summary);

        if (!string.IsNullOrWhiteSpace(analysis.FunctionalImpact))
        {
            lines.Add("Impacto funcional: " + analysis.FunctionalImpact);
        }

        if (analysis.UserChanges.Count > 0)
        {
            lines.Add("Mudanças para o usuário: " + string.Join("; ", analysis.UserChanges));
        }

        return string.Join("\n", lines);
    }

    private static string BuildText(Decision decision)
    {
        var lines = new List<string>();

        if (!string.IsNullOrWhiteSpace(decision.Module))
        {
            lines.Add("Módulo: " + decision.Module);
        }

        lines.Add("Decisão: " + decision.Title);

        if (!string.IsNullOrWhiteSpace(decision.Description))
        {
            lines.Add("Detalhes: " + decision.Description);
        }

        return string.Join("\n", lines);
    }
}
