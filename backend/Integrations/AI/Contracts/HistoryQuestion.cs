using System.Text.Json.Serialization;
using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Integrations.AI.Contracts;

// primeira chamada do "pergunte ao historico": a IA le a pergunta e devolve um HistoryFilter
public sealed class HistoryInterpretInput
{
    public required string Question { get; init; }

    // "esse mes", "semana passada": a IA precisa saber que dia e hoje
    public DateOnly Today { get; init; }

    public IReadOnlyList<HistoryInputModule> Modules { get; init; } = new List<HistoryInputModule>();

    // da mais nova pra mais antiga, pra resolver "nessa versao" e "na ultima versao"
    public IReadOnlyList<HistoryInputRelease> Releases { get; init; } = new List<HistoryInputRelease>();
}

public sealed class HistoryInputModule
{
    public required string Name { get; init; }
    public string? Description { get; init; }
}

public sealed class HistoryInputRelease
{
    public required string TagName { get; init; }
    public bool IsDraft { get; init; }
    public DateOnly? PublishedAt { get; init; }
}

// o que a IA entendeu da pergunta. Tudo opcional: o que vier preenchido vira filtro da busca
public sealed class HistoryFilter
{
    public string? Module { get; init; }

    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    public string? ReleaseTag { get; init; }

    public ChangeType? ChangeType { get; init; }

    // "as mais criticas": dessa criticidade pra cima
    public Criticality? MinCriticality { get; init; }

    // do que a pergunta trata ("separacao", "configuracao"). Vira vetor e ordena por proximidade
    public string? Subject { get; init; }

    // o banco guarda em UTC: o dia da pergunta e o dia daqui, do comeco dele ate o comeco do seguinte
    [JsonIgnore]
    public DateTime? FromUtc => From?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();

    [JsonIgnore]
    public DateTime? ToUtcExclusive => To?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime();
}

// segunda chamada: a IA responde a pergunta so com o que a busca trouxe
public sealed class HistoryAnswerInput
{
    public required string Question { get; init; }
    public DateOnly Today { get; init; }

    public IReadOnlyList<HistoryAnswerInputCommit> Commits { get; init; } = new List<HistoryAnswerInputCommit>();
    public IReadOnlyList<HistoryAnswerInputDecision> Decisions { get; init; } = new List<HistoryAnswerInputDecision>();
}

public sealed class HistoryAnswerInputCommit
{
    public int Id { get; init; }
    public required string CommitSha { get; init; }
    public DateTime CommitTimestamp { get; init; }
    public string? ReleaseTag { get; init; }

    public ChangeType ChangeType { get; init; }
    public Criticality Criticality { get; init; }
    public IReadOnlyList<string> Modules { get; init; } = new List<string>();

    public required string Summary { get; init; }
    public IReadOnlyList<string> UserChanges { get; init; } = new List<string>();
    public string? Location { get; init; }
}

public sealed class HistoryAnswerInputDecision
{
    public int Id { get; init; }
    public DateTime DecidedAt { get; init; }
    public string? Module { get; init; }
    public string? ReleaseTag { get; init; }

    public required string Title { get; init; }
    public string? Description { get; init; }
}

// a resposta vem em camadas pra tela nao despejar um textao: resumo, as mudancas principais
// (da mais importante pra menos) e, quando sao muitas, as menores em Others (so titulo)
public sealed class HistoryAnswerResult
{
    public required string Summary { get; init; }

    public IReadOnlyList<HistoryAnswerItem> Items { get; init; } = new List<HistoryAnswerItem>();
    public IReadOnlyList<HistoryAnswerItem> Others { get; init; } = new List<HistoryAnswerItem>();
}

public sealed class HistoryAnswerItem
{
    public required string Title { get; init; }
    public string? Text { get; init; }
    public string? Detail { get; init; }

    // de onde a mudanca saiu: e o que aparece como fonte na tela
    public IReadOnlyList<int> CommitIds { get; init; } = new List<int>();
    public IReadOnlyList<int> DecisionIds { get; init; } = new List<int>();
}
