using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

public static class HistoryInterpretPrompt
{
    private const string Instructions = """
        Você interpreta perguntas sobre o histórico de mudanças de um sistema, para o ChangeTrace.
        Você não responde a pergunta: só a transforma em filtros de busca. Não leia nem altere
        arquivos: tudo o que você precisa está neste texto.

        A busca é feita em análises de commits e em decisões de negócio. Preencha só o que a
        pergunta pede; o resto fica null. Na dúvida, deixe null: filtro errado esconde a resposta.

        - module: o módulo de que a pergunta fala, com o nome exatamente como está na lista de
          módulos. Use só quando a pergunta cai claramente em um módulo da lista. Se o assunto
          pode estar em vários módulos, deixe null e use subject.
        - from e to: o período, no formato yyyy-MM-dd, calculado a partir da data de hoje.
          "esse mês" vai do dia 1 até hoje; "semana passada" é de segunda a domingo da semana
          anterior; "ontem" é from e to no mesmo dia. Sem período na pergunta, os dois ficam null.
        - releaseTag: a versão, com a tag exatamente como está na lista de versões. "nessa
          versão" ou "na versão atual" é a primeira da lista; "na última versão publicada" é
          a primeira que não é rascunho.
        - changeType: só quando a pergunta pede um tipo de mudança. Feature (funcionalidade
          nova), Improvement (melhoria), Fix (correção, bug), Refactor, Performance, Security
          ou Chore.
        - minCriticality: só quando a pergunta fala de criticidade ou risco. "as mais críticas",
          "críticas" ou "de risco" é High; "criticidade média ou maior" é Medium.
        - subject: do que a pergunta trata, em poucas palavras, do jeito que apareceria no
          resumo de um commit ("fluxo de estoque na separação", "cálculo de imposto na nota").
          Não repita período, versão, tipo nem criticidade aqui. Se a pergunta é só "o que
          mudou" em um período ou versão, sem assunto, deixe null.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "module": "string ou null",
          "from": "yyyy-MM-dd ou null",
          "to": "yyyy-MM-dd ou null",
          "releaseTag": "string ou null",
          "changeType": "Feature|Improvement|Fix|Refactor|Performance|Security|Chore ou null",
          "minCriticality": "Low|Medium|High|Critical ou null",
          "subject": "string ou null"
        }
        """;

    public static string Build(HistoryInterpretInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(Instructions);

        prompt.AppendLine();
        prompt.AppendLine($"=== HOJE: {input.Today:yyyy-MM-dd} ({input.Today:dddd}) ===");

        prompt.AppendLine();
        prompt.AppendLine("=== MÓDULOS ===");

        foreach (var module in input.Modules)
        {
            var line = $"- {module.Name}";

            if (!string.IsNullOrWhiteSpace(module.Description))
            {
                line += $": {module.Description.Trim()}";
            }

            prompt.AppendLine(line);
        }

        prompt.AppendLine();
        prompt.AppendLine("=== VERSÕES (da mais nova para a mais antiga) ===");

        foreach (var release in input.Releases)
        {
            var when = release.IsDraft ? "rascunho, em desenvolvimento" : $"publicada em {release.PublishedAt:yyyy-MM-dd}";

            prompt.AppendLine($"- {release.TagName} ({when})");
        }

        prompt.AppendLine();
        prompt.AppendLine("=== PERGUNTA ===");
        prompt.AppendLine(input.Question.Trim());

        return prompt.ToString();
    }
}
