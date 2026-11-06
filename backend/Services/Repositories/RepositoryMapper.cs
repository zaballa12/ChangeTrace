using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Integrations.AI;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Services.Repositories;

public interface IRepositoryMapper
{
    /// <summary>Mapeia o codigo em codePath e grava o resultado no contexto do repositorio.</summary>
    Task MapAsync(Repository repository, string codePath, CancellationToken cancellationToken);
}

/// <summary>
/// Mapeamento do repositorio: pede ao provider de IA configurado no repositorio o resumo
/// do sistema e a lista de modulos. A gravacao passa pelo RepositoryContextService.
/// Mesmo caminho do CommitAnalyzer: nao sabe qual IA e, so fala com o IAIProvider.
/// </summary>
public sealed class RepositoryMapper : IRepositoryMapper
{
    private readonly IAIProviderFactory _aiProviderFactory;
    private readonly IRepositoryContextService _contextService;
    private readonly ILogger<RepositoryMapper> _logger;

    public RepositoryMapper(
        IAIProviderFactory aiProviderFactory,
        IRepositoryContextService contextService,
        ILogger<RepositoryMapper> logger)
    {
        _aiProviderFactory = aiProviderFactory;
        _contextService = contextService;
        _logger = logger;
    }

    public async Task MapAsync(Repository repository, string codePath, CancellationToken cancellationToken)
    {
        if (repository.Settings == null)
        {
            throw new InvalidOperationException($"Repositorio {repository.FullName} sem RepositorySettings.");
        }

        _logger.LogInformation("Mapeando {Repository}", repository.FullName);

        var ai = _aiProviderFactory.Get(repository.Settings.AiProvider);

        var input = new RepositoryMappingInput
        {
            RepositoryId = repository.Id,
            RepositoryFullName = repository.FullName,
            CodePath = codePath
        };

        var result = await ai.MapRepositoryAsync(input, cancellationToken);

        await _contextService.SaveMappingAsync(repository.Id, result, cancellationToken);

        _logger.LogInformation("{Repository} mapeado: {Count} modulo(s) sugerido(s) pela IA",
            repository.FullName, result.Modules.Count);
    }
}
