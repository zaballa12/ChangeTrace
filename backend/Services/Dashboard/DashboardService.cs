using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Dashboard;

public interface IDashboardService
{
    Task<DashboardSummaryResponse> GetSummaryAsync(DashboardFilterRequest filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<CountByCriticalityResponse>> CountByCriticalityAsync(
        DashboardFilterRequest filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<CountByChangeTypeResponse>> CountByChangeTypeAsync(
        DashboardFilterRequest filter, CancellationToken cancellationToken);

    Task<IReadOnlyList<CountByAuthorResponse>> CountByAuthorAsync(
        DashboardFilterRequest filter, int top, CancellationToken cancellationToken);

    /// <summary>Parte dos modulos, nao dos commits: um commit pode afetar varios.</summary>
    Task<IReadOnlyList<CountByModuleResponse>> CountByModuleAsync(
        DashboardFilterRequest filter, int top, CancellationToken cancellationToken);

    /// <summary>
    /// Commits por dia. O dia e calculado no fuso de quem consulta (timeZone, ex: America/Sao_Paulo):
    /// sem isso, um commit das 22h em Brasilia cairia no dia seguinte, que e o dia em UTC.
    /// </summary>
    /// <exception cref="BusinessException">Fuso desconhecido.</exception>
    Task<IReadOnlyList<CountByDayResponse>> CountByDayAsync(
        DashboardFilterRequest filter, string? timeZone, CancellationToken cancellationToken);
}

/// <summary>
/// Consultas agregadas do dashboard. Todas aceitam o mesmo recorte (repositorio e periodo)
/// e devolvem contagem, nao registros. As contas sao feitas no banco, dentro da consulta.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private const int MaxTopItems = 100;

    private readonly AppDbContext _db;

    public DashboardService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryResponse> GetSummaryAsync(
        DashboardFilterRequest filter, CancellationToken cancellationToken)
    {
        // uma ida ao banco so, com todas as contagens
        var totais = await FilterCommits(filter)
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

        // nenhum commit no recorte: o GroupBy nao devolve linha
        if (totais == null)
        {
            return new DashboardSummaryResponse(0, 0, 0, 0, 0, 0, 0, 0);
        }

        return new DashboardSummaryResponse(
            totais.Total,
            totais.Analyzed,
            totais.Pending,
            totais.Failed,
            totais.Breaking,
            totais.Additions,
            totais.Deletions,
            totais.ChangedFiles);
    }

    public async Task<IReadOnlyList<CountByCriticalityResponse>> CountByCriticalityAsync(
        DashboardFilterRequest filter, CancellationToken cancellationToken)
    {
        var commits = FilterCommits(filter);

        // agrupa na tabela de analises: o EF nao traduz GroupBy sobre navegacao
        var contagens = await _db.CommitAnalyses
            .AsNoTracking()
            .Where(a => commits.Any(c => c.Id == a.CommitId))
            .GroupBy(a => a.Criticality)
            .Select(g => new CountByCriticalityResponse(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return contagens.OrderBy(x => x.Criticality).ToList();
    }

    public async Task<IReadOnlyList<CountByChangeTypeResponse>> CountByChangeTypeAsync(
        DashboardFilterRequest filter, CancellationToken cancellationToken)
    {
        var commits = FilterCommits(filter);

        var contagens = await _db.CommitAnalyses
            .AsNoTracking()
            .Where(a => commits.Any(c => c.Id == a.CommitId))
            .GroupBy(a => a.ChangeType)
            .Select(g => new CountByChangeTypeResponse(g.Key, g.Count()))
            .ToListAsync(cancellationToken);

        return contagens.OrderByDescending(x => x.Count).ToList();
    }

    public async Task<IReadOnlyList<CountByAuthorResponse>> CountByAuthorAsync(
        DashboardFilterRequest filter, int top, CancellationToken cancellationToken)
    {
        // o tipo anonimo e ordenavel no SQL; o record so depois de materializar
        var contagens = await FilterCommits(filter)
            .Where(x => x.AuthorName != null)
            .GroupBy(x => x.AuthorName!)
            .Select(g => new { Chave = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(Math.Clamp(top, 1, MaxTopItems))
            .ToListAsync(cancellationToken);

        var response = new List<CountByAuthorResponse>();

        foreach (var contagem in contagens)
        {
            response.Add(new CountByAuthorResponse(contagem.Chave, contagem.Total));
        }

        return response;
    }

    public async Task<IReadOnlyList<CountByModuleResponse>> CountByModuleAsync(
        DashboardFilterRequest filter, int top, CancellationToken cancellationToken)
    {
        var commits = FilterCommits(filter);

        var contagens = await _db.CommitModules
            .AsNoTracking()
            .Where(m => commits.Any(c => c.Id == m.CommitAnalysis!.CommitId))
            .GroupBy(m => m.ModuleName)
            .Select(g => new { Chave = g.Key, Total = g.Count() })
            .OrderByDescending(x => x.Total)
            .Take(Math.Clamp(top, 1, MaxTopItems))
            .ToListAsync(cancellationToken);

        var response = new List<CountByModuleResponse>();

        foreach (var contagem in contagens)
        {
            response.Add(new CountByModuleResponse(contagem.Chave, contagem.Total));
        }

        return response;
    }

    public async Task<IReadOnlyList<CountByDayResponse>> CountByDayAsync(
        DashboardFilterRequest filter, string? timeZone, CancellationToken cancellationToken)
    {
        var fuso = "UTC";

        if (!string.IsNullOrWhiteSpace(timeZone))
        {
            fuso = timeZone;
        }

        // o nome vai direto pro SQL: um fuso invalido derrubaria a consulta com erro 500
        if (!TimeZoneInfo.TryFindSystemTimeZoneById(fuso, out _))
        {
            throw new BusinessException($"Fuso horário desconhecido: {fuso}");
        }

        // o Npgsql traduz ConvertTimeBySystemTimeZoneId pra "AT TIME ZONE"; o .Date pega o dia ja no fuso
        var contagens = await FilterCommits(filter)
            .GroupBy(x => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(x.CommitTimestamp, fuso).Date)
            .Select(g => new { Dia = g.Key, Total = g.Count() })
            .OrderBy(x => x.Dia)
            .ToListAsync(cancellationToken);

        var response = new List<CountByDayResponse>();

        foreach (var contagem in contagens)
        {
            response.Add(new CountByDayResponse(DateOnly.FromDateTime(contagem.Dia), contagem.Total));
        }

        return response;
    }

    /// <summary>Recorte comum a todas as consultas.</summary>
    private IQueryable<Commit> FilterCommits(DashboardFilterRequest filter)
    {
        var query = _db.Commits.AsNoTracking();

        if (filter.RepositoryId != null)
        {
            query = query.Where(x => x.RepositoryId == filter.RepositoryId);
        }

        if (filter.From != null)
        {
            query = query.Where(x => x.CommitTimestamp >= filter.From);
        }

        if (filter.To != null)
        {
            query = query.Where(x => x.CommitTimestamp <= filter.To);
        }

        return query;
    }
}
