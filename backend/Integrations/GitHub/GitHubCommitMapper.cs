using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Integrations.GitHub.Dtos;

namespace ChangeTrace.Api.Integrations.GitHub;

/// <summary>
/// Converte um commit listado pela API do GitHub em commit do ChangeTrace, pronto pra fila de analise.
/// Usado pela importacao do historico e pela criacao de releases.
/// </summary>
public static class GitHubCommitMapper
{
    /// <summary>Merge so junta mudancas que ja sao analisadas nos commits que ele traz.</summary>
    public static bool IsMerge(GitHubCommitListItem githubCommit)
    {
        return githubCommit.Parents.Count > 1;
    }

    /// <summary>
    /// Commit novo. Pending vai pra fila; NotAnalyzed (historico importado) espera alguem pedir.
    /// Linhas e arquivos a analise busca depois, commit a commit.
    /// </summary>
    public static Commit ToCommit(int repositoryId, GitHubCommitListItem githubCommit, CommitStatus status)
    {
        var commit = new Commit
        {
            RepositoryId = repositoryId,
            Status = status,
            CommitSha = githubCommit.Sha,
            Message = githubCommit.Commit.Message,
            CommitUrl = githubCommit.HtmlUrl,
            CreatedAt = DateTime.UtcNow
        };

        var author = githubCommit.Commit.Author;

        if (author != null)
        {
            commit.AuthorName = author.Name;
            commit.AuthorEmail = author.Email;
            commit.CommitTimestamp = author.Date.UtcDateTime;
        }

        return commit;
    }
}
