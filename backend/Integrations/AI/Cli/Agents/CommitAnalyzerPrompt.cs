using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

/// <summary>
/// Pedido de cada analise de commit: so os dados do commit.
/// As instrucoes e o contexto do repositorio ficam no subagent (ver CommitAnalyzerAgent).
/// </summary>
public static class CommitAnalyzerPrompt
{
    public static string Build(CommitAnalysisInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(
            $"Use o subagent {CommitAnalyzerAgent.Name(input)} para analisar o commit abaixo " +
            "e devolva a resposta dele exatamente como veio, sem comentar nem reformatar.");

        prompt.AppendLine();
        prompt.AppendLine("=== COMMIT ===");
        prompt.AppendLine($"Repositorio: {input.RepositoryFullName}");
        prompt.AppendLine($"SHA: {input.CommitSha}");
        prompt.AppendLine($"Autor: {input.AuthorName}");
        prompt.AppendLine($"Data: {input.CommitTimestamp:yyyy-MM-dd HH:mm}");
        prompt.AppendLine($"Mensagem: {input.CommitMessage}");

        prompt.AppendLine();
        prompt.AppendLine($"=== ARQUIVOS ALTERADOS ({input.Files.Count}) ===");

        foreach (var file in input.Files)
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
