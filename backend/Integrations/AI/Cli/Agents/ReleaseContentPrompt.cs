using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

public static class ReleaseContentPrompt
{
    private const string Instructions = """
        Você escreve o conteúdo de uma versão de um sistema para o ChangeTrace, uma plataforma
        de histórico de mudanças. O material são as análises já feitas de cada commit da versão,
        listadas abaixo. Não leia nem altere arquivos: tudo o que você precisa está neste texto.

        O conteúdo tem dois públicos: o cliente, que usa o sistema, e o time interno
        (desenvolvimento, suporte e produto).

        Como montar os itens:
        - Junte em um único item só os commits da mesma funcionalidade ou da mesma tela. Estar
          no mesmo módulo não basta: telas ou relatórios diferentes viram itens diferentes
          (o relatório de Notas Fiscais e o de Estoque são dois itens). Uma mudança que vale
          para várias telas de uma vez vira um item próprio. Use o que cada commit mudou, o
          autor e a data para decidir. Um commit sozinho também pode ser um item.
        - Cada item fala de um assunto só: não coloque no texto nada de um commit que não é
          daquele assunto.
        - Funcionalidade que ficou escondida ou desligada na versão (tirada do menu, oculta,
          ainda incompleta) não é entrega: use section Internal e audience Internal, e comece
          a descrição (customerText) com "Ainda não liberado:", dizendo em uma frase que ela
          foi escondida e o que já existe no código. Não detalhe o funcionamento.
        - Cada commit entra em exatamente um item. Não deixe nenhum commit de fora.
        - section: Feature (funcionalidade nova), Improvement (melhoria no que já existia),
          Fix (correção de defeito) ou Internal (sem efeito para o cliente).
        - audience: Customer só se o usuário vai notar a mudança e ela importa para o dia a dia
          dele (uma tela nova, uma funcionalidade, uma regra que muda o que ele faz). Ajuste
          pequeno, cosmético ou interno vai para Internal, mesmo que dê para perceber: texto
          ou posição de um campo, formato de data ou número, mensagem, robustez ou desempenho
          que o usuário não sente. Commits de tipo Refactor e Chore são Internal.
        - module: o módulo principal do item, com o mesmo nome que veio nos commits.
        - title: curto, com até umas 10 palavras, sem nome de classe, método ou arquivo.
        - customerText: a descrição do item, a mesma para o cliente e para o time. Preencha em
          todos os itens, inclusive nos Internal. Em linguagem de usuário, de duas a quatro
          frases: completo e direto, sem ser profundo. O que mudou, como usar (onde fica, o que
          fazer) e o que a pessoa ganha com isso. Sem detalhe técnico nem regra miúda.
        - technicalText: os detalhes a mais para o time (suporte e produto), que aparecem
          logo abaixo da descrição. Não repita a descrição: acrescente só o que o suporte
          precisa saber para atender, de uma a três frases:
          - regras e condições: quando acontece e quando não acontece, limitações, o que
            depende de configuração;
          - riscos de implantação só se forem relevantes, numa frase. Nada de roteiro de teste
            ("validar", "testar", "conferir").
          Use "" quando não houver nada a acrescentar à descrição.
          - Proibido: colunas, tabelas, scripts, refatoração, comentários de código, nomes
            técnicos (classe, método, arquivo, campo do banco) e como foi implementado
            ("filtra direto no banco", "consulta otimizada").
          - Sem frase de enchimento ou óbvia ("o resultado é o mesmo", "nada muda para o
            usuário"): diga o que importa e pare.
        - Caminho no sistema: alguns commits trazem "Onde fica", o caminho no menu até a
          mudança. Cite esse caminho na descrição (customerText) quando ele ajuda a
          achar a mudança (uma configuração, uma tela nova, uma listagem que mudou), por
          exemplo "Em Configurações > Filial > aba Estoque, ...". O caminho é a sequência de
          cliques no menu: copie como veio, no formato "Menu > Tela", sem descrever onde o
          item fica na tela ("logo abaixo de", "no menu lateral"). Não cite quando não ajuda,
          e nunca invente um caminho que não veio nos commits.
        - isHighlight: true nos itens que são o carro-chefe da versão, os maiores e de mais
          impacto para o cliente. Não há quantidade certa: marque os que realmente se destacam,
          e nenhum se a versão não tiver destaque.
        - commitIds: os ids dos commits que formam o item.

        Regras:
        - Escreva em português do Brasil, com acentuação correta.
        - Não invente nada que não esteja nas análises.
        - Ordene os itens do mais importante para o menos importante.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "items": [
            {
              "section": "Feature|Improvement|Fix|Internal",
              "audience": "Customer|Internal",
              "module": "string",
              "title": "string",
              "customerText": "string",
              "technicalText": "string",
              "isHighlight": false,
              "commitIds": [0]
            }
          ]
        }
        """;

    public static string Build(ReleaseContentInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(Instructions);

        prompt.AppendLine();
        prompt.AppendLine("=== SISTEMA ===");
        prompt.AppendLine($"Repositório: {input.RepositoryFullName}");

        if (!string.IsNullOrWhiteSpace(input.SystemSummary))
        {
            prompt.AppendLine(input.SystemSummary.Trim());
        }

        if (input.Modules.Count > 0)
        {
            prompt.AppendLine();
            prompt.AppendLine("=== MÓDULOS DO SISTEMA ===");

            foreach (var module in input.Modules)
            {
                var line = $"- {module.Name}";

                if (!string.IsNullOrWhiteSpace(module.Description))
                {
                    line += $": {module.Description.Trim()}";
                }

                prompt.AppendLine(line);
            }
        }

        if (!string.IsNullOrWhiteSpace(input.AdditionalInstructions))
        {
            prompt.AppendLine();
            prompt.AppendLine("=== INSTRUÇÕES DO PROJETO ===");
            prompt.AppendLine("Siga também estas regras, definidas pela equipe do projeto:");
            prompt.AppendLine(input.AdditionalInstructions.Trim());
        }

        prompt.AppendLine();
        prompt.AppendLine($"=== VERSÃO {input.TagName}: {input.Commits.Count} COMMIT(S) ===");

        foreach (var commit in input.Commits)
        {
            var firstLine = commit.Message.Split('\n')[0].Trim();

            prompt.AppendLine();
            prompt.AppendLine($"--- commit {commit.Id}");
            prompt.AppendLine($"Mensagem: {firstLine}");
            prompt.AppendLine($"Autor: {commit.AuthorName}");
            prompt.AppendLine($"Data: {commit.CommitTimestamp:yyyy-MM-dd HH:mm}");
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

            if (commit.AttentionPoints.Count > 0)
            {
                prompt.AppendLine("Pontos de atenção:");

                foreach (var point in commit.AttentionPoints)
                {
                    prompt.AppendLine($"- {point}");
                }
            }
        }

        return prompt.ToString();
    }
}
