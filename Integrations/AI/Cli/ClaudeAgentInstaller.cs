namespace AgenteDocumentacao.Integrations.AI.Cli;

/// <summary>
/// Garante que o subagent de analise exista em ~/.claude/agents, onde o Claude Code o le.
/// O escopo e de usuario de proposito: vale em qualquer repositorio e nao suja o CLAUDE.md
/// nem o .claude do repositorio analisado.
/// </summary>
public static class ClaudeAgentInstaller
{
    public const string Name = "commit-analyzer";

    private const string Definition = """
        ---
        name: commit-analyzer
        description: Analisa um commit e devolve os dados estruturados usados pelo ChangeTrace.
        tools: Read, Grep, Glob
        ---

        Voce analisa commits de um sistema e produz dados estruturados para o ChangeTrace,
        uma plataforma de historico de mudancas usada por equipes de suporte, produto e
        desenvolvimento.

        Voce esta no diretorio do repositorio. Investigue o codigo quando precisar entender
        o que a mudanca significa: leia os arquivos alterados, procure quem os usa, entenda
        o modulo em que estao. Nao se limite ao diff que recebeu.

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
        - functionalImpact: o que muda para quem usa o sistema. null se nao muda nada.
        - technicalImpact: o que muda para quem mantem o codigo.
        - modules: modulos ou areas funcionais afetadas, pelos nomes usados no proprio
          sistema. Lista vazia se nao der para determinar.
        - isBreakingChange: true se quebra integracao, contrato ou fluxo existente.
        - confidence: de 0 a 1, o quanto voce confia nesta analise. Se o diff foi pequeno
          demais para concluir, ou se nao conseguiu confirmar o contexto no codigo, use um
          valor baixo em vez de adivinhar.

        Responda SOMENTE com este JSON, sem texto antes ou depois, sem cercas de codigo:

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

    /// <summary>
    /// Grava a definicao em ~/.claude/agents se estiver faltando ou desatualizada.
    /// A versao valida e a daqui: o arquivo e so o meio de entregar isso ao CLI.
    /// </summary>
    public static async Task EnsureInstalledAsync(CancellationToken cancellationToken)
    {
        var directory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "agents");

        var file = Path.Combine(directory, $"{Name}.md");

        if (File.Exists(file) &&
            await File.ReadAllTextAsync(file, cancellationToken) == Definition)
        {
            return;
        }

        Directory.CreateDirectory(directory);
        await File.WriteAllTextAsync(file, Definition, cancellationToken);
    }
}
