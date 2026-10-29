using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using ChangeTrace.Api.Integrations.AI;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services;

public interface IRepositoryContextService
{
    Task<RepositoryContextResponse> GetAsync(int repositoryId, CancellationToken cancellationToken);

    /// <summary>Grava o que o usuario editou na tela. Substitui o contexto inteiro.</summary>
    /// <exception cref="BusinessException">Modulo sem nome ou com nome repetido.</exception>
    Task<RepositoryContextResponse> UpdateAsync(
        int repositoryId, UpdateRepositoryContextRequest request, CancellationToken cancellationToken);

    /// <summary>Apaga resumo e modulos e coloca o repositorio na fila de mapeamento.</summary>
    Task<RepositoryContextResponse> RemapAsync(int repositoryId, CancellationToken cancellationToken);

    /// <summary>Grava o resultado do mapeamento. As instrucoes adicionais do usuario ficam.</summary>
    Task SaveMappingAsync(int repositoryId, RepositoryMapResult result, CancellationToken cancellationToken);
}

/// <summary>
/// Regras e gravacoes do contexto da IA. Tanto a tela quanto o mapeamento gravam por aqui,
/// entao as regras valem pros dois.
/// </summary>
public sealed class RepositoryContextService : IRepositoryContextService
{
    private readonly AppDbContext _db;
    private readonly RepositoryMappingQueue _mappingQueue;

    public RepositoryContextService(AppDbContext db, RepositoryMappingQueue mappingQueue)
    {
        _db = db;
        _mappingQueue = mappingQueue;
    }

    public async Task<RepositoryContextResponse> GetAsync(int repositoryId, CancellationToken cancellationToken)
    {
        var context = await FindAsync(repositoryId, tracking: false, cancellationToken);

        return RepositoryContextResponse.From(context);
    }

    public async Task<RepositoryContextResponse> UpdateAsync(
        int repositoryId, UpdateRepositoryContextRequest request, CancellationToken cancellationToken)
    {
        var context = await FindAsync(repositoryId, tracking: true, cancellationToken);

        var modules = request.Modules
            .Select(x => CreateModule(x.Name, x.Description, x.Paths))
            .ToList();

        // o usuario ve a mensagem e corrige; nada e gravado pela metade.
        // compara sem os espacos das pontas: o StringNormalizationInterceptor so limpa na gravacao
        if (modules.Any(x => string.IsNullOrWhiteSpace(x.Name)))
            throw new BusinessException("Todo módulo precisa de um nome.");

        // nome repetido deixaria a classificacao ambigua (e o banco tem indice unico nisso)
        var repetido = modules
            .GroupBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(x => x.Count() > 1);

        if (repetido != null)
            throw new BusinessException($"O módulo \"{repetido.Key}\" aparece mais de uma vez.");

        context.Summary = request.Summary;
        context.AdditionalInstructions = request.AdditionalInstructions;
        ReplaceModules(context, modules);

        await _db.SaveChangesAsync(cancellationToken);

        return RepositoryContextResponse.From(context);
    }

    public async Task<RepositoryContextResponse> RemapAsync(int repositoryId, CancellationToken cancellationToken)
    {
        var context = await FindAsync(repositoryId, tracking: true, cancellationToken);

        // as instrucoes adicionais sao do usuario e ficam
        context.Summary = null;
        ReplaceModules(context, new List<RepositoryModule>());

        await _db.SaveChangesAsync(cancellationToken);

        // so enfileira depois de gravar: o worker tem que encontrar o contexto ja vazio
        _mappingQueue.Enqueue(repositoryId);

        return RepositoryContextResponse.From(context);
    }

    public async Task SaveMappingAsync(
        int repositoryId, RepositoryMapResult result, CancellationToken cancellationToken)
    {
        var context = await FindAsync(repositoryId, tracking: true, cancellationToken);

        // a IA pode repetir nome ou mandar modulo sem nome: descarta esses em vez de
        // recusar o mapeamento inteiro, como a tela faria
        var modules = result.Modules
            .Select(x => CreateModule(x.Name, x.Description, x.Paths))
            .Where(x => !string.IsNullOrWhiteSpace(x.Name))
            .DistinctBy(x => x.Name.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToList();

        context.Summary = result.Summary;
        ReplaceModules(context, modules);

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <param name="tracking">false pra so leitura: o EF nao acompanha mudancas.</param>
    /// <exception cref="NotFoundException">Repositorio sem contexto.</exception>
    private async Task<RepositoryContext> FindAsync(
        int repositoryId, bool tracking, CancellationToken cancellationToken)
    {
        var query = _db.RepositoryContexts.Include(x => x.Modules).AsQueryable();

        if (!tracking)
        {
            query = query.AsNoTracking();
        }

        var context = await query.FirstOrDefaultAsync(x => x.RepositoryId == repositoryId, cancellationToken);

        if (context == null)
        {
            throw new NotFoundException($"Contexto do repositório {repositoryId} não encontrado.");
        }

        return context;
    }

    /// <summary>O EF apaga do banco os modulos que sairem da colecao.</summary>
    private static void ReplaceModules(RepositoryContext context, IEnumerable<RepositoryModule> modules)
    {
        context.Modules.Clear();

        foreach (var module in modules)
            context.Modules.Add(module);

        context.UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Monta o modulo. Nome e descricao sao limpos na gravacao pelo StringNormalizationInterceptor;
    /// as pastas sao uma lista, que o interceptor nao alcanca, entao a limpeza delas e aqui.
    /// </summary>
    private static RepositoryModule CreateModule(string? name, string? description, IEnumerable<string>? paths)
    {
        var module = new RepositoryModule();

        if (name != null)
        {
            module.Name = name;
        }

        module.Description = description;

        if (paths != null)
        {
            foreach (var path in paths)
            {
                var cleanPath = path.Trim();

                if (cleanPath.Length > 0)
                {
                    module.Paths.Add(cleanPath);
                }
            }
        }

        return module;
    }
}
