using System.ComponentModel.DataAnnotations;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Api.Dtos;

public sealed record AskHistoryRequest([Required, MaxLength(1000)] string Question);

public sealed record HistoryCommitSourceResponse(
    int CommitId,
    string CommitSha,
    DateTime CommitTimestamp,
    string? ReleaseTag,
    ChangeType ChangeType,
    Criticality Criticality,
    IReadOnlyList<string> Modules,
    string Summary);

// Filter vai junto pra tela mostrar como a pergunta foi entendida.
// Commits e Decisions sao as fontes: os itens de Items e Others apontam pra elas pelo id
public sealed record HistoryAnswerResponse(
    string Summary,
    HistoryFilter Filter,
    IReadOnlyList<HistoryAnswerItem> Items,
    IReadOnlyList<HistoryAnswerItem> Others,
    IReadOnlyList<HistoryCommitSourceResponse> Commits,
    IReadOnlyList<DecisionResponse> Decisions);
