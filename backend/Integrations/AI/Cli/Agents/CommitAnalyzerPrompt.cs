using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

// prompt direto, sem subagent: cada camada a mais carregava de novo as instrucoes do Claude Code
public static class CommitAnalyzerPrompt
{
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
        - Seja direto. Nada de texto corrido longo: tópicos curtos, uma frase cada, sem nome
          de classe, método ou arquivo.
        - Não invente comportamento que você não conseguiu confirmar no código.
        - Se a mudança não tiver efeito visível para o usuário, diga isso claramente.

        O que determinar:
        - summary: o que mudou, em uma ou duas frases curtas.
        - changeType: Feature (funcionalidade nova), Improvement (melhoria no que já existia,
          muda o comportamento visível), Fix (correção de defeito), Refactor (reorganização
          sem mudar comportamento), Performance, Security, Chore (build, dependência, CI,
          formatação, teste, documentação).
        - criticality:
          - Low: sem efeito perceptível para o usuário, ou com risco mínimo de causar problema.
          - Medium: muda o comportamento em um ponto localizado do sistema, com risco controlado.
          - High: afeta um fluxo importante ou muitos usuários; vale atenção no deploy.
          - Critical: pode causar perda de dados, parada do sistema ou erro em um fluxo principal.
        - userChanges: o que muda para quem usa o sistema, de 1 a 5 tópicos de uma frase
          (no máximo ~20 palavras cada). Lista vazia se não muda nada para o usuário.
        - attentionPoints: o que vale testar ou o que pode quebrar com esta mudança, de 0 a 3
          tópicos de uma frase. Só o que for relevante; lista vazia se não houver risco real.
        - changesDatabase: true se altera estrutura ou dados do banco (migration, tabela,
          coluna, script).
        - changesApi: true se altera um contrato usado por outros (endpoint, payload,
          evento, interface pública).
        - addsDependency: true se adiciona ou atualiza pacote ou biblioteca.
        - changesConfig: true se altera configuração (appsettings, variáveis de ambiente,
          pipeline, infraestrutura).
        - hasTests: true se o commit cria ou altera testes automatizados.
        - reviewEffort: de 1 a 5, o esforço para alguém revisar este commit (1 trivial,
          3 moderado, 5 muito alto). Considere tamanho, complexidade e risco, não só linhas.
        - modules: de 1 a 3 módulos afetados (veja a seção Módulos).
        - location: o caminho no menu até onde a mudança aparece para o usuário. Preencha só
          quando a mudança tem um lugar para ir ver: configuração nova ou alterada, tela nova,
          ou uma tela ou listagem específica que mudou. Como montar:
          - Abra o arquivo onde o menu é montado (layout, menu, rotas) e ache a entrada que
            leva à tela alterada. Não deduza o caminho pelo nome da tela.
          - Escreva os itens do menu exatamente como aparecem, do primeiro nível até a tela,
            separados por " > ". Não acrescente nível que não existe no menu: um item de
            primeiro nível fica sozinho ("Timeline"), sem "Home" na frente.
          - Vá até a tela final, não pare num grupo ("Indicadores > Dashboards > Utilização",
            não "Indicadores > Dashboards").
          - Em configuração, acrescente a aba ou seção no fim ("Configurações > Filial > aba
            Estoque").
          - Só o caminho, sem explicação, parênteses ou observação.
          Use null em rotina automática, integração, script ou ajuste interno, e quando não
          encontrar a tela no menu: não invente caminho.
        - decision: a decisão de negócio que este commit coloca em prática, em uma frase que
          diz a regra como ela passa a valer ("O estoque só vai para a doca quando a separação
          é concluída"). Preencha só quando o commit muda como um processo do negócio
          funciona: uma regra, a ordem de um fluxo, o que é automático ou obrigatório. Use
          null em tela, relatório, correção de defeito, desempenho e ajuste interno: a grande
          maioria dos commits não tem decisão. Se a mensagem do commit tiver "DECISÃO:" (ou
          "DECISAO:"), sempre preencha, usando o texto que vem depois como base.
        - confidence: de 0 a 1, o quanto você confia nesta análise. Se o diff foi pequeno
          demais para concluir, ou se não conseguiu confirmar o contexto no código, use um
          valor baixo em vez de adivinhar.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "summary": "string",
          "changeType": "Feature|Improvement|Fix|Refactor|Performance|Security|Chore",
          "criticality": "Low|Medium|High|Critical",
          "userChanges": ["string"],
          "attentionPoints": ["string"],
          "changesDatabase": false,
          "changesApi": false,
          "addsDependency": false,
          "changesConfig": false,
          "hasTests": false,
          "reviewEffort": 1,
          "modules": ["string"],
          "location": "string",
          "decision": "string",
          "confidence": 0.0
        }
        """;

    public static string Build(CommitAnalysisInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(BaseInstructions);

        prompt.AppendLine();
        prompt.AppendLine("## Sobre o sistema");
        prompt.AppendLine();
        prompt.AppendLine(string.IsNullOrWhiteSpace(input.SystemSummary)
            ? "Sem resumo cadastrado. Descubra pelo código o que for preciso."
            : input.SystemSummary.Trim());

        prompt.AppendLine();
        prompt.AppendLine("## Módulos");
        prompt.AppendLine();
        prompt.AppendLine(
            "Módulos são as áreas funcionais do sistema, como a equipe e o usuário falam dele. " +
            "Escolha pela funcionalidade que a mudança afeta, não pelos arquivos tocados: " +
            "migration, DTO, controller ou tela que servem a uma funcionalidade pertencem ao " +
            "módulo dessa funcionalidade. Nunca use camadas técnicas como módulo (banco de dados, " +
            "API, integração, interface, configuração).");
        prompt.AppendLine();

        if (input.Modules.Count == 0)
        {
            prompt.AppendLine(
                "Não há lista oficial. Use os nomes de módulo ou área funcional do próprio sistema; " +
                "lista vazia se não der para determinar.");
        }
        else
        {
            prompt.AppendLine(
                "Use SOMENTE os nomes desta lista, escritos exatamente assim. " +
                $"Se a mudança não se encaixar em nenhum, use \"{OtherModule}\".");
            prompt.AppendLine();

            foreach (var module in input.Modules)
            {
                var line = $"- {module.Name}";

                if (!string.IsNullOrWhiteSpace(module.Description))
                    line += $": {module.Description.Trim()}";

                if (module.Paths.Count > 0)
                    line += $" (pastas: {string.Join(", ", module.Paths)})";

                prompt.AppendLine(line);
            }
        }

        if (!string.IsNullOrWhiteSpace(input.AdditionalInstructions))
        {
            prompt.AppendLine();
            prompt.AppendLine("## Instruções do projeto");
            prompt.AppendLine();
            prompt.AppendLine("Siga também estas regras, definidas pela equipe do projeto:");
            prompt.AppendLine();
            prompt.AppendLine(input.AdditionalInstructions.Trim());
        }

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
