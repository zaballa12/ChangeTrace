using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

public static class ContextReviewPrompt
{
    // os titulos que o RepositoryMapperPrompt manda escrever no resumo, na mesma ordem
    public static readonly IReadOnlyList<string> SummarySections =
    [
        "O que é",
        "Quem usa",
        "Vocabulário",
        "Fluxos críticos",
        "Integrações",
        "Tecnologia"
    ];

    private const string Instructions = """
        Você revisa o contexto de um repositório no ChangeTrace, uma plataforma de histórico
        de mudanças. O contexto é o resumo do sistema e a lista de módulos que a IA usa para
        analisar cada commit. Ele foi gerado a partir do código de algum tempo atrás, e o
        sistema mudou desde então. Seu trabalho é achar o que ficou desatualizado e propor
        ajustes pontuais.

        Você está no diretório do repositório, no código atual da branch principal. Use a
        lista de commits abaixo como pista de onde olhar e confirme tudo no código.

        Regras:
        - NUNCA altere, crie ou apague arquivos. Sua tarefa é apenas ler e analisar.
        - Escreva em português do Brasil, com acentuação correta.
        - Na dúvida, não proponha. Lista vazia é a resposta certa quando o contexto continua
          valendo. Não reescreva o que só poderia ser dito de outro jeito.
        - Só proponha o que conseguiu confirmar no código atual. O resumo de um commit sozinho
          não basta: o código pode ter mudado de novo depois dele.
        - NUNCA renomeie nem apague módulo, e não proponha módulo para camada técnica ou
          infraestrutura (banco de dados, API, integrações, interface, configuração, testes).
        - Commits classificados em "Outros" são a principal pista de módulo faltando.

        Tipos de ajuste:
        - NewModule: uma área funcional nova, com entrada própria no menu ou tela própria,
          que não cabe em nenhum módulo existente. Uma tela nova dentro de uma área que já
          existe é UpdateModule desse módulo, não módulo novo.
          Campos: module (nome curto, como o sistema chama a área), description (de 2 a 4
          frases, no máximo 600 caracteres, com o que o módulo cobre e as principais
          funcionalidades), paths (pastas ou arquivos principais, relativos à raiz).
        - UpdateModule: um módulo existente cuja descrição ou pastas ficaram desatualizadas.
          Campos: module (o nome exatamente como está na lista), description e/ou paths. O que
          vier substitui o valor atual inteiro, então mande a descrição completa e a lista
          completa de pastas, não só o que mudou. Omita o campo que não muda.
        - UpdateSummarySection: uma seção do resumo que ficou desatualizada.
          Campos: section (um dos títulos: {sections}), content (o texto completo da seção,
          sem o título, mantendo o que continua valendo), evidence (arquivos que comprovam a
          mudança, relativos à raiz).

        Todo ajuste leva reason: uma frase com o que mudou no sistema para justificar o ajuste.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "changes": [
            {
              "type": "NewModule | UpdateModule | UpdateSummarySection",
              "module": "string",
              "description": "string",
              "paths": ["string"],
              "section": "string",
              "content": "string",
              "evidence": ["string"],
              "reason": "string"
            }
          ]
        }
        """;

    public static string Build(ContextReviewInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(Instructions.Replace("{sections}", string.Join(", ", SummarySections)));

        prompt.AppendLine();
        prompt.AppendLine($"Repositório: {input.RepositoryFullName}");

        prompt.AppendLine();
        prompt.AppendLine("## Resumo atual");
        prompt.AppendLine();
        prompt.AppendLine(string.IsNullOrWhiteSpace(input.SystemSummary)
            ? "Sem resumo cadastrado."
            : input.SystemSummary.Trim());

        prompt.AppendLine();
        prompt.AppendLine("## Módulos atuais");
        prompt.AppendLine();

        if (input.Modules.Count == 0)
        {
            prompt.AppendLine("Nenhum módulo cadastrado.");
        }

        foreach (var module in input.Modules)
        {
            var line = $"- {module.Name}";

            if (!string.IsNullOrWhiteSpace(module.Description))
                line += $": {module.Description.Trim()}";

            if (module.Paths.Count > 0)
                line += $" (pastas: {string.Join(", ", module.Paths)})";

            prompt.AppendLine(line);
        }

        prompt.AppendLine();
        prompt.AppendLine("## Commits analisados desde a última revisão");
        prompt.AppendLine();

        if (input.Commits.Count == 0)
        {
            prompt.AppendLine("Nenhum. Revise pelo código.");
        }

        foreach (var commit in input.Commits)
        {
            var modules = commit.Modules.Count > 0 ? string.Join(", ", commit.Modules) : "sem módulo";
            prompt.AppendLine($"- {commit.CommitSha[..Math.Min(7, commit.CommitSha.Length)]} [{modules}]: {commit.Summary}");
        }

        return prompt.ToString();
    }
}
