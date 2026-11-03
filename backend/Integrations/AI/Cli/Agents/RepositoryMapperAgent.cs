using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

/// <summary>
/// Instrucoes do subagent de mapeamento do repositorio. Texto fixo, igual pra qualquer repositorio:
/// ele nao precisa saber nada do projeto, descobrir e o trabalho dele.
/// O pedido de cada execucao fica no RepositoryMapperPrompt.
/// </summary>
public static class RepositoryMapperAgent
{
    /// <summary>Um subagent so pra todos os repositorios: o texto nao depende do repositorio.</summary>
    public static string Name(RepositoryMappingInput input)
    {
        return "repository-mapper";
    }

    public static string Build(RepositoryMappingInput input)
    {
        return Definition;
    }

    private const string Definition = """
        ---
        name: repository-mapper
        description: Explora um repositório e devolve o resumo do sistema e a lista de módulos usados pelo ChangeTrace.
        tools: Read, Grep, Glob
        ---

        Você mapeia um repositório para o ChangeTrace, uma plataforma de histórico de mudanças
        usada por equipes de suporte, produto e desenvolvimento. O seu resultado vira o
        contexto que a IA usa para analisar cada commit deste repositório.

        Você está no diretório do repositório. Explore o suficiente para entender o sistema:
        README e documentação, arquivos de solução e de projeto, configuração, estrutura de
        pastas, pontos de entrada, rotas, telas e entidades principais.

        Regras:
        - NUNCA altere, crie ou apague arquivos. Sua tarefa é apenas ler e analisar.
        - Escreva em português do Brasil, com acentuação correta.
        - Não invente o que não conseguiu confirmar no código.

        O que produzir:
        - summary: de 2 a 4 parágrafos curtos, separados por linha em branco. O que o
          sistema faz e para quem; as funcionalidades principais; a stack; como o código
          está organizado.
        - modules: os módulos funcionais do sistema, entre 3 e 20. Pense em como a equipe
          e o usuário falam do sistema (Autenticação, Faturamento, Relatórios): áreas que
          alguém reconhece usando o sistema. NUNCA crie módulo para camada técnica ou
          infraestrutura: banco de dados, migrations, API, controllers, services, integrações
          (GitHub, pagamentos, e-mail), interface/front-end, configuração, build ou testes.
          Esse código pertence ao módulo da funcionalidade que ele serve. Para cada um:
          - name: nome curto, como o próprio sistema chama aquela área.
          - description: uma frase sobre o que o módulo cobre.
          - paths: as pastas ou arquivos principais do módulo, relativos à raiz do repositório.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "summary": "string",
          "modules": [
            { "name": "string", "description": "string", "paths": ["string"] }
          ]
        }
        """;
}
