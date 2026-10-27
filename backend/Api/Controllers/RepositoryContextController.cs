using AgenteDocumentacao.Api.Dtos;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

/// <summary>
/// Contexto da IA de um repositorio: resumo do sistema, modulos e instrucoes adicionais.
/// </summary>
[ApiController]
[Route("api/repositories/{repositoryId:int}/context")]
public class RepositoryContextController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly RepositoryMappingQueue _mappingQueue;

    public RepositoryContextController(AppDbContext db, RepositoryMappingQueue mappingQueue)
    {
        _db = db;
        _mappingQueue = mappingQueue;
    }

    [HttpGet]
    public async Task<ActionResult<RepositoryContextResponse>> Get(
        int repositoryId, CancellationToken cancellationToken)
    {
        var context = await _db.RepositoryContexts
            .AsNoTracking()
            .Include(x => x.Modules)
            .FirstOrDefaultAsync(x => x.RepositoryId == repositoryId, cancellationToken);

        if (context is null)
            return NotFound();

        return ToResponse(context);
    }

    [HttpPut]
    public async Task<ActionResult<RepositoryContextResponse>> Update(
        int repositoryId, UpdateRepositoryContextRequest request, CancellationToken cancellationToken)
    {
        var context = await _db.RepositoryContexts
            .Include(x => x.Modules)
            .FirstOrDefaultAsync(x => x.RepositoryId == repositoryId, cancellationToken);

        if (context is null)
            return NotFound();

        var modules = request.Modules
            .Select(x => new RepositoryModule
            {
                Name = x.Name.Trim(),
                Description = string.IsNullOrWhiteSpace(x.Description) ? null : x.Description.Trim(),
                Paths = (x.Paths ?? [])
                    .Select(p => p.Trim())
                    .Where(p => p.Length > 0)
                    .ToList()
            })
            .ToList();

        if (modules.Any(x => x.Name.Length == 0))
            return BadRequest(new { error = "Todo módulo precisa de um nome." });

        var repetido = modules
            .GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(x => x.Count() > 1);

        if (repetido is not null)
            return BadRequest(new { error = $"O módulo \"{repetido.Key}\" aparece mais de uma vez." });

        context.Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim();
        context.AdditionalInstructions = string.IsNullOrWhiteSpace(request.AdditionalInstructions)
            ? null
            : request.AdditionalInstructions.Trim();

        context.Modules.Clear();
        foreach (var module in modules)
            context.Modules.Add(module);

        context.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return ToResponse(context);
    }

    /// <summary>
    /// Apaga resumo e modulos (as instrucoes adicionais ficam) e coloca o repositorio
    /// na fila de mapeamento. Ate terminar, os commits do repositorio esperam.
    /// </summary>
    [HttpPost("remap")]
    public async Task<ActionResult<RepositoryContextResponse>> Remap(
        int repositoryId, CancellationToken cancellationToken)
    {
        var context = await _db.RepositoryContexts
            .Include(x => x.Modules)
            .FirstOrDefaultAsync(x => x.RepositoryId == repositoryId, cancellationToken);

        if (context is null)
            return NotFound();

        context.Summary = null;
        context.Modules.Clear();
        context.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        _mappingQueue.Enqueue(repositoryId);

        return ToResponse(context);
    }

    private static RepositoryContextResponse ToResponse(RepositoryContext context) =>
        new(context.Summary,
            context.AdditionalInstructions,
            context.Modules
                .OrderBy(x => x.Name)
                .Select(x => new RepositoryModuleDto(x.Name, x.Description, x.Paths))
                .ToList(),
            context.UpdatedAt);
}
