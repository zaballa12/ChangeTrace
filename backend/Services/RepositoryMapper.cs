using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Integrations.AI.Cli;

namespace AgenteDocumentacao.Services;

public interface IRepositoryMapper
{
    /// <summary>Preenche resumo e modulos do contexto do repositorio. Quem chama grava.</summary>
    Task MapAsync(Repository repository, string codePath, CancellationToken cancellationToken);
}

/// <summary>
/// Mapeamento inicial: o repository-mapper explora o codigo e devolve o resumo
/// do sistema e a lista de modulos. Substitui o que houver; as instrucoes adicionais ficam.
/// </summary>
public sealed class RepositoryMapper : IRepositoryMapper
{
    private readonly ClaudeRepositoryMapper _claude;
    private readonly ILogger<RepositoryMapper> _logger;

    public RepositoryMapper(ClaudeRepositoryMapper claude, ILogger<RepositoryMapper> logger)
    {
        _claude = claude;
        _logger = logger;
    }

    public async Task MapAsync(Repository repository, string codePath, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Mapeando {Repository}", repository.FullName);

        var result = await _claude.MapAsync(repository.FullName, codePath, cancellationToken);

        var context = repository.Context ??= new RepositoryContext();

        context.Summary = result.Summary;
        context.UpdatedAt = DateTime.UtcNow;

        context.Modules.Clear();

        // nome repetido viola o indice unico: fica o primeiro
        foreach (var module in result.Modules.DistinctBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            context.Modules.Add(new RepositoryModule
            {
                Name = module.Name.Trim(),
                Description = module.Description?.Trim(),
                Paths = module.Paths.ToList()
            });
        }

        _logger.LogInformation("{Repository} mapeado: {Count} modulo(s)", repository.FullName, context.Modules.Count);
    }
}
