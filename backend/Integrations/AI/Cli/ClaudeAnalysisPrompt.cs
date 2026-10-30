using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli;

/// <summary>
/// Monta o prompt de cada execucao: so o contexto variavel do commit.
/// As instrucoes e o contexto do repositorio vivem no subagent (ver CommitAnalyzerAgent).
/// </summary>
public static class ClaudeAnalysisPrompt
{
    public static string Build(CommitAnalysisInput context)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(
            $"Use o subagent {CommitAnalyzerAgent.Name(context.RepositoryId)} para analisar o commit abaixo " +
            "e devolva a resposta dele exatamente como veio, sem comentar nem reformatar.");

        prompt.AppendLine();
        prompt.AppendLine("=== COMMIT ===");
        prompt.AppendLine($"Repositorio: {context.RepositoryFullName}");
        prompt.AppendLine($"SHA: {context.CommitSha}");
        prompt.AppendLine($"Autor: {context.AuthorName}");
        prompt.AppendLine($"Data: {context.CommitTimestamp:yyyy-MM-dd HH:mm}");
        prompt.AppendLine($"Mensagem: {context.CommitMessage}");

        prompt.AppendLine();
        prompt.AppendLine($"=== ARQUIVOS ALTERADOS ({context.Files.Count}) ===");

        foreach (var file in context.Files)
        {
            prompt.AppendLine();
            prompt.AppendLine($"--- {file.FileName} [{file.Status}] +{file.Additions} -{file.Deletions}");

            if (!string.IsNullOrEmpty(file.Patch))
            {
                prompt.AppendLine(file.Patch);
            }
        }

        return prompt.ToString();
    }
}
