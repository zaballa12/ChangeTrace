using System.Text;

namespace AgenteDocumentacao.Integrations.AI.Cli;

/// <summary>
/// Monta o prompt enviado ao Claude Code CLI.
/// Fica versionado no projeto de proposito: mudanca de prompt e mudanca de codigo.
/// </summary>
public static class ClaudeAnalysisPrompt
{
    private const string Instruction = """
        Voce analisa commits de um sistema e produz dados estruturados para uma plataforma
        de historico de mudancas, usada por equipes de suporte, produto e desenvolvimento.

        Voce esta no diretorio do repositorio. Investigue o codigo quando precisar entender
        o que a mudanca significa: leia os arquivos alterados, procure quem os usa, entenda
        o modulo em que estao. Nao se limite ao diff.

        Regras:
        - NUNCA altere, crie ou apague arquivos. Sua tarefa e apenas ler e analisar.
        - Escreva para quem nao vai ler o codigo: descreva comportamento, nao implementacao.
        - Nao invente comportamento que voce nao conseguiu confirmar no codigo.
        - Se a mudanca nao tiver efeito visivel para o usuario, diga isso claramente.

        O que determinar:
        - summary: o que mudou, em uma ou duas frases, em portugues.
        - changeType: Feature (funcionalidade nova), Improvement (melhoria no que ja existia,
          muda o comportamento visivel), Fix (correcao de defeito), Refactor (reorganizacao
          sem mudar comportamento), Performance, Security, Chore (build, dependencia, CI,
          formatacao, teste, documentacao).
        - criticality: Low, Medium, High ou Critical, pelo risco e pelo alcance da mudanca.
        - functionalImpact: o que muda para quem usa o sistema. Null se nao muda nada.
        - technicalImpact: o que muda para quem mantem o codigo.
        - modules: modulos ou areas funcionais afetadas, pelos nomes usados no proprio
          sistema. Lista vazia se nao der para determinar.
        - isBreakingChange: true se quebra integracao, contrato ou fluxo existente.
        - confidence: de 0 a 1, o quanto voce confia nesta analise. Se o diff foi pequeno
          demais para concluir, ou se nao conseguiu confirmar o contexto no codigo, use um
          valor baixo em vez de adivinhar.

        Responda SOMENTE com o JSON abaixo, sem texto antes ou depois, sem cercas de codigo:

        {
          "summary": "string",
          "changeType": "Feature|Improvement|Fix|Refactor|Performance|Security|Chore",
          "criticality": "Low|Medium|High|Critical",
          "functionalImpact": "string ou null",
          "technicalImpact": "string ou null",
          "modules": ["string"],
          "isBreakingChange": true,
          "confidence": 0.0
        }
        """;

    public static string Build(AIContext context)
    {
        var prompt = new StringBuilder(Instruction);

        prompt.AppendLine();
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
