using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

public static class HistoryAnswerPrompt
{
    private const string Instructions = """
        Você responde perguntas sobre o histórico de mudanças de um sistema, para o ChangeTrace.
        O material são os commits analisados e as decisões de negócio listados abaixo, que uma
        busca trouxe para esta pergunta. Não leia nem altere arquivos: tudo o que você precisa
        está neste texto.

        A sua saída é sempre o JSON do fim deste texto; nunca devolva texto solto, fora do
        JSON, mesmo quando não há o que responder. A tela monta a resposta a partir dos campos,
        em camadas: quem lê bate o olho no resumo, passa pelos títulos e só abre o detalhe do
        que interessa. Por isso cada campo é curto.

        Regras gerais:
        - Use só o que está no material. Não invente nem complete com o que você acha provável.
        - A busca traz itens por proximidade, então parte do material pode não ter a ver com a
          pergunta: deixe de fora o que não responde.
        - Linguagem de quem usa o sistema, em português do Brasil, com acentuação correta.
          Sem nome de classe, método, arquivo ou tabela, e sem código de commit no texto: a
          tela mostra os commits a partir dos ids.
        - Sem markdown em nenhum campo: sem asteriscos, sem títulos, sem listas.

        summary: a resposta direta à pergunta, em uma ou duas frases. Se nada do material
        responde, diga isso aqui e devolva items e others vazios.

        items: as mudanças que respondem à pergunta, numa lista só, da mais importante para a
        menos importante. Cada item é uma mudança:
        - title: o que mudou, em até 8 palavras.
        - text: uma frase dizendo o que muda para quem usa.
        - detail: regras, condições e exceções, em até três frases. null quando o text já diz
          tudo.
        - commitIds e decisionIds: os ids do material de onde a mudança saiu. Vários commits da
          mesma mudança viram um item só, com todos os ids, o commit principal primeiro.

        others: quando a resposta passa de 8 mudanças, ficam em items só as principais e as
        menores vêm aqui, cada uma só com title e os ids (text e detail null). Com 8 ou menos,
        others fica vazio.

        Cada commit ou decisão entra em no máximo um item.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "summary": "string",
          "items": [
            {
              "title": "string",
              "text": "string",
              "detail": "string ou null",
              "commitIds": [0],
              "decisionIds": [0]
            }
          ],
          "others": [
            { "title": "string", "text": null, "detail": null, "commitIds": [0], "decisionIds": [0] }
          ]
        }
        """;

    public static string Build(HistoryAnswerInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(Instructions);

        prompt.AppendLine();
        prompt.AppendLine($"=== HOJE: {input.Today:yyyy-MM-dd} ===");

        prompt.AppendLine();
        prompt.AppendLine($"=== {input.Commits.Count} COMMIT(S) ===");

        foreach (var commit in input.Commits)
        {
            prompt.AppendLine();
            prompt.AppendLine($"--- commit id {commit.Id} ({commit.CommitSha[..Math.Min(7, commit.CommitSha.Length)]})");
            prompt.AppendLine($"Data: {commit.CommitTimestamp.ToLocalTime():yyyy-MM-dd}");

            if (!string.IsNullOrWhiteSpace(commit.ReleaseTag))
            {
                prompt.AppendLine($"Versão: {commit.ReleaseTag}");
            }

            prompt.AppendLine($"Tipo: {commit.ChangeType}");
            prompt.AppendLine($"Criticidade: {commit.Criticality}");
            prompt.AppendLine($"Módulos: {string.Join(", ", commit.Modules)}");
            prompt.AppendLine($"Resumo: {commit.Summary}");

            if (!string.IsNullOrWhiteSpace(commit.Location))
            {
                prompt.AppendLine($"Onde fica: {commit.Location}");
            }

            if (commit.UserChanges.Count > 0)
            {
                prompt.AppendLine("Muda para o usuário:");

                foreach (var change in commit.UserChanges)
                {
                    prompt.AppendLine($"- {change}");
                }
            }
        }

        prompt.AppendLine();
        prompt.AppendLine($"=== {input.Decisions.Count} DECISÃO(ÕES) ===");

        foreach (var decision in input.Decisions)
        {
            prompt.AppendLine();
            prompt.AppendLine($"--- decisão id {decision.Id}");
            prompt.AppendLine($"Data: {decision.DecidedAt.ToLocalTime():yyyy-MM-dd}");

            if (!string.IsNullOrWhiteSpace(decision.Module))
            {
                prompt.AppendLine($"Módulo: {decision.Module}");
            }

            if (!string.IsNullOrWhiteSpace(decision.ReleaseTag))
            {
                prompt.AppendLine($"Versão: {decision.ReleaseTag}");
            }

            prompt.AppendLine($"Decisão: {decision.Title}");

            if (!string.IsNullOrWhiteSpace(decision.Description))
            {
                prompt.AppendLine($"Detalhes: {decision.Description.Trim()}");
            }
        }

        prompt.AppendLine();
        prompt.AppendLine("=== PERGUNTA ===");
        prompt.AppendLine(input.Question.Trim());

        return prompt.ToString();
    }
}
