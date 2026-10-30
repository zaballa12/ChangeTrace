using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Integrations.AI.Cli.Agents;

/// <summary>
/// Pedido de cada mapeamento de repositorio: qual repositorio mapear.
/// As instrucoes ficam no subagent (ver RepositoryMapperAgent).
/// </summary>
public static class RepositoryMapperPrompt
{
    public static string Build(RepositoryMappingInput input)
    {
        return $"Use o subagent {RepositoryMapperAgent.Name(input)} para mapear o repositório " +
               $"{input.RepositoryFullName} e devolva a resposta dele exatamente como veio, " +
               "sem comentar nem reformatar.";
    }
}
