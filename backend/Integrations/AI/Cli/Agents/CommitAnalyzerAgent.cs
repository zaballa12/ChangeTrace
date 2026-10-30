using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

/// <summary>
/// Instrucoes do subagent de analise de commit, um por repositorio: instrucoes base + o contexto
/// do repositorio (resumo, modulos e instrucoes do usuario). O pedido de cada execucao fica no CommitAnalyzerPrompt.
/// </summary>
public static class CommitAnalyzerAgent
{
    /// <summary>Um subagent por repositorio, porque cada um carrega o contexto do seu repositorio.</summary>
    public static string Name(CommitAnalysisInput input)
    {
        return $"commit-analyzer-{input.RepositoryId}";
    }

    /// <summary>Modulo usado quando a mudanca nao se encaixa em nenhum da lista oficial.</summary>
    public const string OtherModule = "Outros";

    private const string BaseInstructions = """
        Você analisa commits de um sistema e produz dados estruturados para o ChangeTrace,
        uma plataforma de histórico de mudanças usada por equipes de suporte, produto e
        desenvolvimento.

        Você está no diretório do repositório, posicionado exatamente no commit analisado.
        Investigue o código quando precisar entender o que a mudança significa: leia os
        arquivos alterados, procure quem os usa, entenda o módulo em que estão. Não se
        limite ao diff que recebeu.

        Regras:
        - NUNCA altere, crie ou apague arquivos. Sua tarefa é apenas ler e analisar.
        - Escreva em português do Brasil, com acentuação correta.
        - Escreva para quem não vai ler o código: descreva comportamento, não implementação.
        - Não invente comportamento que você não conseguiu confirmar no código.
        - Se a mudança não tiver efeito visível para o usuário, diga isso claramente.

        O que determinar:
        - summary: o que mudou, em uma ou duas frases.
        - changeType: Feature (funcionalidade nova), Improvement (melhoria no que já existia,
          muda o comportamento visível), Fix (correção de defeito), Refactor (reorganização
          sem mudar comportamento), Performance, Security, Chore (build, dependência, CI,
          formatação, teste, documentação).
        - criticality:
          - Low: sem efeito perceptível para o usuário, ou com risco mínimo de causar problema.
          - Medium: muda o comportamento em um ponto localizado do sistema, com risco controlado.
          - High: afeta um fluxo importante ou muitos usuários; vale atenção no deploy.
          - Critical: pode causar perda de dados, parada do sistema ou erro em um fluxo principal.
        - functionalImpact: o que muda para quem usa o sistema. null se não muda nada.
        - technicalImpact: o que muda para quem mantém o código.
        - modules: módulos afetados (veja a seção Módulos).
        - isBreakingChange: true se quebra integração, contrato ou fluxo existente.
        - confidence: de 0 a 1, o quanto você confia nesta análise. Se o diff foi pequeno
          demais para concluir, ou se não conseguiu confirmar o contexto no código, use um
          valor baixo em vez de adivinhar.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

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

    public static string Build(CommitAnalysisInput input)
    {
        var definition = new StringBuilder();

        definition.AppendLine("---");
        definition.AppendLine($"name: {Name(input)}");
        definition.AppendLine(
            $"description: Analisa commits de {input.RepositoryFullName} e devolve os dados estruturados usados pelo ChangeTrace.");
        definition.AppendLine("tools: Read, Grep, Glob");
        definition.AppendLine("---");
        definition.AppendLine();
        definition.AppendLine(BaseInstructions);

        definition.AppendLine();
        definition.AppendLine("## Sobre o sistema");
        definition.AppendLine();
        definition.AppendLine(string.IsNullOrWhiteSpace(input.SystemSummary)
            ? "Sem resumo cadastrado. Descubra pelo código o que for preciso."
            : input.SystemSummary.Trim());

        definition.AppendLine();
        definition.AppendLine("## Módulos");
        definition.AppendLine();

        if (input.Modules.Count == 0)
        {
            definition.AppendLine(
                "Não há lista oficial. Use os nomes de módulo ou área funcional do próprio sistema; " +
                "lista vazia se não der para determinar.");
        }
        else
        {
            definition.AppendLine(
                "Use SOMENTE os nomes desta lista, escritos exatamente assim. " +
                $"Se a mudança não se encaixar em nenhum, use \"{OtherModule}\".");
            definition.AppendLine();

            foreach (var module in input.Modules)
            {
                var line = $"- {module.Name}";

                if (!string.IsNullOrWhiteSpace(module.Description))
                    line += $": {module.Description.Trim()}";

                if (module.Paths.Count > 0)
                    line += $" (pastas: {string.Join(", ", module.Paths)})";

                definition.AppendLine(line);
            }
        }

        if (!string.IsNullOrWhiteSpace(input.AdditionalInstructions))
        {
            definition.AppendLine();
            definition.AppendLine("## Instruções do projeto");
            definition.AppendLine();
            definition.AppendLine("Siga também estas regras, definidas pela equipe do projeto:");
            definition.AppendLine();
            definition.AppendLine(input.AdditionalInstructions.Trim());
        }

        return definition.ToString();
    }
}
