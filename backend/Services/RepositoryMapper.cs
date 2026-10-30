using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.AI.Cli;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Services;

public interface IRepositoryMapper
{
    /// <summary>Mapeia o codigo em codePath e grava o resultado no contexto do repositorio.</summary>
    Task MapAsync(Repository repository, string codePath, CancellationToken cancellationToken);
}

/// <summary>
/// Mapeamento inicial: o repository-mapper explora o codigo e devolve o resumo
/// do sistema e a lista de modulos. A gravacao passa pelo RepositoryContextService.
/// </summary>
public sealed class RepositoryMapper : IRepositoryMapper
{
    private readonly ClaudeRepositoryMapper _claude;
    private readonly IRepositoryContextService _contextService;
    private readonly ILogger<RepositoryMapper> _logger;

    public RepositoryMapper(
        ClaudeRepositoryMapper claude,
        IRepositoryContextService contextService,
        ILogger<RepositoryMapper> logger)
    {
        _claude = claude;
        _contextService = contextService;
        _logger = logger;
    }

    public async Task MapAsync(Repository repository, string codePath, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Mapeando {Repository}", repository.FullName);

        var input = new RepositoryMappingInput
        {
            RepositoryFullName = repository.FullName,
            CodePath = codePath
        };

        var result = await _claude.MapAsync(input, cancellationToken);

        await _contextService.SaveMappingAsync(repository.Id, result, cancellationToken);

        _logger.LogInformation("{Repository} mapeado: {Count} modulo(s) sugerido(s) pela IA",
            repository.FullName, result.Modules.Count);
    }
}
