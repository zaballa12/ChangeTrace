using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

// rastro de cada ajuste que a revisao do contexto aplicou sozinha, com o antes e o depois
public class RepositoryContextChange
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    public ContextChangeType Type { get; set; }

    // nome do modulo ou titulo da secao do resumo
    public string Target { get; set; } = string.Empty;

    // nulo quando o modulo e novo
    public string? Before { get; set; }

    public string After { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public DateTime CreatedAt { get; set; }
}
