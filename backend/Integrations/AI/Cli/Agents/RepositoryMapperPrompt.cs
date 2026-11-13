using System.Text;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

public static class RepositoryMapperPrompt
{
    private const string Instructions = """
        Você mapeia um repositório para o ChangeTrace, uma plataforma de histórico de mudanças
        usada por equipes de suporte, produto e desenvolvimento. O seu resultado é a base de
        tudo o que a IA faz depois neste repositório: analisar cada commit, agrupar as mudanças
        por funcionalidade e escrever o conteúdo de cada versão para o cliente e para o time.
        Por isso ele precisa ser completo, e não um resumo rápido.

        Você está no diretório do repositório. Explore a fundo para entender o sistema:
        README e documentação, arquivos de solução e de projeto, configuração, estrutura de
        pastas, pontos de entrada, rotas, menus, telas, relatórios, entidades principais,
        perfis de acesso e integrações.

        Regras:
        - NUNCA altere, crie ou apague arquivos. Sua tarefa é apenas ler e analisar.
        - Escreva em português do Brasil, com acentuação correta.
        - Não invente o que não conseguiu confirmar no código. Quando não der para confirmar
          uma seção, escreva "Não identificado" nela.

        O que produzir:
        - summary: texto simples, sem Markdown, com as seções abaixo, nesta ordem. Cada seção
          começa com o título dela em uma linha, e as seções são separadas por linha em branco.
          - O que é: o que o sistema faz e para quem, em um parágrafo.
          - Quem usa: os perfis de usuário e o que cada um faz no sistema.
          - Vocabulário: os termos do negócio que aparecem no sistema, um por linha, cada um
            com uma explicação curta. Use os nomes como o usuário os vê nas telas.
          - Fluxos críticos: os processos que não podem parar nem errar, um por linha.
          - Integrações: os sistemas externos com que o sistema conversa e para quê, um por linha.
          - Tecnologia: a stack e como o código está organizado, em um parágrafo.
        - modules: os módulos funcionais do sistema, entre 3 e 20. Pense em como a equipe
          e o usuário falam do sistema (Autenticação, Faturamento, Relatórios): áreas que
          alguém reconhece usando o sistema. NUNCA crie módulo para camada técnica ou
          infraestrutura: banco de dados, migrations, API, controllers, services, integrações
          (GitHub, pagamentos, e-mail), interface/front-end, configuração, build ou testes.
          Esse código pertence ao módulo da funcionalidade que ele serve. Para cada um:
          - name: nome curto, como o próprio sistema chama aquela área.
          - description: de 2 a 4 frases, com no máximo 600 caracteres. O que o módulo cobre
            e as principais funcionalidades dele (telas, relatórios, cadastros, processos),
            com os nomes como aparecem no sistema.
          - paths: as pastas ou arquivos principais do módulo, relativos à raiz do repositório.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de código:

        {
          "summary": "string",
          "modules": [
            { "name": "string", "description": "string", "paths": ["string"] }
          ]
        }
        """;

    public static string Build(RepositoryMappingInput input)
    {
        var prompt = new StringBuilder();

        prompt.AppendLine(Instructions);
        prompt.AppendLine();
        prompt.AppendLine($"Repositório: {input.RepositoryFullName}");

        return prompt.ToString();
    }
}
