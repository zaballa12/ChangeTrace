using Pgvector;

namespace ChangeTrace.Api.Domain.Entities;

// decisao de negocio do projeto, na linha do tempo: a IA registra pela analise do commit
// (CommitId preenchido) ou alguem cadastra pela tela (CommitId nulo)
public class Decision
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    public int? CommitId { get; set; }
    public Commit? Commit { get; set; }

    public DateTime DecidedAt { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? Module { get; set; }

    public DateTime CreatedAt { get; set; }

    // vetor do titulo e da descricao, pra busca por assunto. Nulo enquanto nao foi gerado
    public Vector? Embedding { get; set; }
}
