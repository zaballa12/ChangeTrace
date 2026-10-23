using AgenteDocumentacao.Api.Dtos;
using AgenteDocumentacao.Data;
using AgenteDocumentacao.Domain.Entities;
using AgenteDocumentacao.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Api.Controllers;

/// <summary>
/// Consultas agregadas do dashboard. Todas aceitam o mesmo recorte
/// (repositorio e periodo) e devolvem contagem, nao registros.
/// </summary>
[ApiController]
[Route("api/dashboard")]
public class DashboardController : ControllerBase
{
    private const int DefaultTopItems = 10;

    private readonly AppDbContext _db;

    public DashboardController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryResponse>> Summary(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var query = Filtrar(repositoryId, from, to);

        // uma ida ao banco so, com todas as contagens
        var totais = await query
            .GroupBy(x => 1)
            .Select(g => new
            {
                Total = g.Count(),
                Analyzed = g.Count(x => x.Status == CommitStatus.Analyzed),
                Pending = g.Count(x => x.Status == CommitStatus.Pending),
                Failed = g.Count(x => x.Status == CommitStatus.Failed),
                Breaking = g.Count(x => x.Analysis != null && x.Analysis.IsBreakingChange),
                Additions = g.Sum(x => x.Additions),
                Deletions = g.Sum(x => x.Deletions),
                ChangedFiles = g.Sum(x => x.ChangedFilesCount)
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (totais is null)
            return new DashboardSummaryResponse(0, 0, 0, 0, 0, 0, 0, 0);

        return new DashboardSummaryResponse(
            totais.Total, totais.Analyzed, totais.Pending, totais.Failed,
            totais.Breaking, totais.Additions, totais.Deletions, totais.ChangedFiles);
    }

    [HttpGet("by-criticality")]
    public async Task<ActionResult<IReadOnlyList<CountByCriticalityResponse>>> ByCriticality(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var commits = Filtrar(repositoryId, from, to);

        // agrupa na tabela de analises: o EF nao traduz GroupBy sobre navegacao
        var contagens = await _db.CommitAnalyses
            .AsNoTracking()
            .Where(a => commits.Any(c => c.Id == a.CommitId))
            .GroupBy(a => a.Criticality)
            .Select(g => new CountByCriticalityResponse(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return contagens.OrderBy(x => x.Criticality).ToList();
    }

    [HttpGet("by-change-type")]
    public async Task<ActionResult<IReadOnlyList<CountByChangeTypeResponse>>> ByChangeType(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        var commits = Filtrar(repositoryId, from, to);

        var contagens = await _db.CommitAnalyses
            .AsNoTracking()
            .Where(a => commits.Any(c => c.Id == a.CommitId))
            .GroupBy(a => a.ChangeType)
            .Select(g => new CountByChangeTypeResponse(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return contagens.OrderByDescending(x => x.Count).ToList();
    }

    [HttpGet("by-author")]
    public async Task<ActionResult<IReadOnlyList<CountByAuthorResponse>>> ByAuthor(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int top = DefaultTopItems,
        CancellationToken cancellationToken = default)
    {
        // o tipo anonimo e ordenavel no SQL; o record so depois de materializar
        var contagens = await Filtrar(repositoryId, from, to)
            .Where(x => x.AuthorName != null)
            .GroupBy(x => x.AuthorName!)
            .Select(g => new { Chave = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(Math.Clamp(top, 1, 100))
            .ToListAsync(cancellationToken);

        return contagens
            .Select(x => new CountByAuthorResponse(x.Chave, x.Total))
            .ToList();

    }

    /// <summary>Parte dos modulos, nao dos commits: um commit pode afetar varios.</summary>
    [HttpGet("by-module")]
    public async Task<ActionResult<IReadOnlyList<CountByModuleResponse>>> ByModule(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int top = DefaultTopItems,
        CancellationToken cancellationToken = default)
    {
        var commits = Filtrar(repositoryId, from, to);

        var contagens = await _db.CommitModules
            .AsNoTracking()
            .Where(m => commits.Any(c => c.Id == m.CommitAnalysis!.CommitId))
            .GroupBy(m => m.ModuleName)
            .Select(g => new { Chave = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(Math.Clamp(top, 1, 100))
            .ToListAsync(cancellationToken);

        return contagens
            .Select(x => new CountByModuleResponse(x.Chave, x.Total))
            .ToList();
    }

    [HttpGet("by-day")]
    /// <summary>
    /// Commits por dia. O dia e calculado no fuso de quem consulta (timeZone, ex: America/Sao_Paulo):
    /// sem isso, um commit das 22h em Brasilia cairia no dia seguinte, que e o dia em UTC.
    /// </summary>
    public async Task<ActionResult<IReadOnlyList<CountByDayResponse>>> ByDay(
        [FromQuery] int? repositoryId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? timeZone,
        CancellationToken cancellationToken)
    {
        var fuso = string.IsNullOrWhiteSpace(timeZone) ? "UTC" : timeZone;

        // o nome vai direto pro SQL: um fuso invalido derrubaria a consulta com erro 500
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(fuso, out _))
            return BadRequest(new { error = $"Fuso horario desconhecido: {fuso}" });

        // o Npgsql traduz ConvertTimeBySystemTimeZoneId pra "AT TIME ZONE"; o .Date pega o dia ja no fuso
        var contagens = await Filtrar(repositoryId, from, to)
            .GroupBy(x => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(x.CommitTimestamp, fuso).Date)
            .Select(g => new { Dia = g.Key, Total = g.Count() })
            .OrderBy(x => x.Dia)
            .ToListAsync(cancellationToken);

        return contagens
            .Select(x => new CountByDayResponse(DateOnly.FromDateTime(x.Dia), x.Total))
            .ToList();
    }

    /// <summary>Recorte comum a todas as consultas.</summary>
    private IQueryable<Commit> Filtrar(int? repositoryId, DateTime? from, DateTime? to)
    {
        var query = _db.Commits.AsNoTracking();

        if (repositoryId is not null)
            query = query.Where(x => x.RepositoryId == repositoryId);

        if (from is not null)
            query = query.Where(x => x.CommitTimestamp >= from);

        if (to is not null)
            query = query.Where(x => x.CommitTimestamp <= to);

        return query;
    }
}
