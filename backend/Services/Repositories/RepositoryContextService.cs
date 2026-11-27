using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using ChangeTrace.Api.Integrations.AI.Cli.Agents;
using ChangeTrace.Api.Integrations.AI.Contracts;

namespace ChangeTrace.Api.Services.Repositories;

public interface IRepositoryContextService
{
    Task<RepositoryContextResponse> GetAsync(int repositoryId, CancellationToken cancellationToken);

    /// <summary>Grava o que o usuario editou na tela. Substitui o contexto inteiro.</summary>
    Task<RepositoryContextResponse> UpdateAsync(
        int repositoryId, UpdateRepositoryContextRequest request, CancellationToken cancellationToken);

    Task<RepositoryContextResponse> RemapAsync(int repositoryId, CancellationToken cancellationToken);

    Task SaveMappingAsync(int repositoryId, RepositoryMappingResult result, CancellationToken cancellationToken);

    Task<RepositoryContextResponse> RequestReviewAsync(int repositoryId, CancellationToken cancellationToken);

    Task<int> ApplyReviewAsync(
        int repositoryId, ContextReviewResult result, string codePath, DateTime reviewedAt,
        CancellationToken cancellationToken);
}

/// <summary>
/// Regras e gravacoes do contexto da IA. Tanto a tela quanto o mapeamento gravam por aqui,
/// entao as regras valem pros dois.
/// </summary>
public sealed class RepositoryContextService : IRepositoryContextService
{
    private readonly AppDbContext _db;

    public RepositoryContextService(AppDbContext db)
    {
        _db = db;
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

        // o mapeamento refaz tudo: revisao na fila perde o sentido
        if (context.ReviewStatus == MappingStatus.Pending)
            context.ReviewStatus = null;

        // Pending coloca o repositorio na fila do RepositoryMappingWorker
        context.MappingStatus = MappingStatus.Pending;
        context.MappingError = null;

        await _db.SaveChangesAsync(cancellationToken);

        return RepositoryContextResponse.From(context);
    }

    public async Task SaveMappingAsync(
        int repositoryId, RepositoryMappingResult result, CancellationToken cancellationToken)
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

        // mapear olha o codigo inteiro: conta como revisao
        context.ReviewedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<RepositoryContextResponse> RequestReviewAsync(
        int repositoryId, CancellationToken cancellationToken)
    {
        var context = await FindAsync(repositoryId, tracking: true, cancellationToken);

        if (context.MappingStatus is MappingStatus.Pending or MappingStatus.Running)
            throw new BusinessException("O repositório está sendo mapeado. Revise depois que terminar.");

        if (context.Summary == null && context.Modules.Count == 0)
            throw new BusinessException("Não há contexto para revisar. Mapeie o repositório primeiro.");

        // Pending coloca na fila do RepositoryMappingWorker
        context.ReviewStatus = MappingStatus.Pending;
        context.ReviewError = null;

        await _db.SaveChangesAsync(cancellationToken);

        return RepositoryContextResponse.From(context);
    }

    // aplica sozinho o que a revisao propos. A IA nao e conferida pelo prompt: o que nao passa
    // nas regras daqui (pasta que nao existe, modulo repetido, secao que nao existe) e descartado
    public async Task<int> ApplyReviewAsync(
        int repositoryId, ContextReviewResult result, string codePath, DateTime reviewedAt,
        CancellationToken cancellationToken)
    {
        var context = await FindAsync(repositoryId, tracking: true, cancellationToken);
        var now = DateTime.UtcNow;
        var applied = 0;

        foreach (var change in result.Changes)
        {
            if (!Enum.TryParse<ContextChangeType>(change.Type, ignoreCase: true, out var type))
                continue;

            var record = type switch
            {
                ContextChangeType.NewModule => AddModule(context, change, codePath),
                ContextChangeType.UpdateModule => UpdateModule(context, change, codePath),
                ContextChangeType.UpdateSummarySection => UpdateSummarySection(context, change, codePath),
                _ => null
            };

            if (record == null)
                continue;

            AddChange(record, repositoryId, type, change.Reason, now);

            applied++;
        }

        if (applied > 0)
            context.UpdatedAt = now;

        context.ReviewedAt = reviewedAt;

        await _db.SaveChangesAsync(cancellationToken);

        return applied;
    }

    private void AddChange(
        RepositoryContextChange change, int repositoryId, ContextChangeType type, string? reason, DateTime now)
    {
        change.RepositoryId = repositoryId;
        change.Type = type;
        // motivo longo demais nao pode derrubar a gravacao da revisao inteira
        change.Reason = reason?.Length > 2000 ? reason[..2000] : reason;
        change.CreatedAt = now;

        _db.RepositoryContextChanges.Add(change);
    }

    private static RepositoryContextChange? AddModule(
        RepositoryContext context, ContextReviewResultChange change, string codePath)
    {
        var name = change.Module?.Trim();

        if (string.IsNullOrEmpty(name) || name.Length > 200 || string.IsNullOrWhiteSpace(change.Description))
            return null;

        if (name.Equals(CommitAnalyzerPrompt.OtherModule, StringComparison.OrdinalIgnoreCase) ||
            FindModule(context, name) != null)
            return null;

        var module = CreateModule(name, change.Description, change.Paths);

        if (module.Description!.Length > 1000 || !PathsExist(codePath, module.Paths))
            return null;

        context.Modules.Add(module);

        return new RepositoryContextChange { Target = name, After = FormatModule(module) };
    }

    private static RepositoryContextChange? UpdateModule(
        RepositoryContext context, ContextReviewResultChange change, string codePath)
    {
        var module = FindModule(context, change.Module);

        if (module == null)
            return null;

        // confere a lista final de pastas mesmo quando so a descricao muda: pasta que sumiu
        // significa que a IA devia ter mandado a lista nova
        var description = string.IsNullOrWhiteSpace(change.Description) ? module.Description : change.Description.Trim();
        var paths = change.Paths == null ? module.Paths : CreateModule(null, null, change.Paths).Paths;

        if (description?.Length > 1000 || !PathsExist(codePath, paths))
            return null;

        var before = FormatModule(module);

        module.Description = description;
        module.Paths = paths.ToList();

        var after = FormatModule(module);

        if (after == before)
            return null;

        return new RepositoryContextChange { Target = module.Name, Before = before, After = after };
    }

    // troca so o texto de uma secao do resumo, entre o titulo dela e o titulo da proxima
    private static RepositoryContextChange? UpdateSummarySection(
        RepositoryContext context, ContextReviewResultChange change, string codePath)
    {
        var section = ContextReviewPrompt.SummarySections
            .FirstOrDefault(x => x.Equals(change.Section?.Trim(), StringComparison.OrdinalIgnoreCase));
        var content = change.Content?.Trim();

        if (section == null || string.IsNullOrEmpty(content) || context.Summary == null)
            return null;

        var evidence = CreateModule(null, null, change.Evidence).Paths;

        if (!PathsExist(codePath, evidence))
            return null;

        var lines = context.Summary.Replace("\r\n", "\n").Split('\n');
        var start = Array.FindIndex(lines, x => IsSectionTitle(x, section));

        // o usuario pode ter apagado ou renomeado o titulo na tela
        if (start < 0)
            return null;

        var end = Array.FindIndex(lines, start + 1, x => ContextReviewPrompt.SummarySections.Any(s => IsSectionTitle(x, s)));

        if (end < 0)
            end = lines.Length;

        var before = string.Join("\n", lines[(start + 1)..end]).Trim();

        if (before == content)
            return null;

        var summary = string.Join("\n", lines[..(start + 1)]) + "\n" + content;

        if (end < lines.Length)
            summary += "\n\n" + string.Join("\n", lines[end..]);

        context.Summary = summary;

        return new RepositoryContextChange { Target = section, Before = before, After = content };
    }

    private static bool IsSectionTitle(string line, string section)
    {
        return line.Trim().TrimEnd(':').Trim().Equals(section, StringComparison.OrdinalIgnoreCase);
    }

    private static RepositoryModule? FindModule(RepositoryContext context, string? name)
    {
        var cleanName = name?.Trim();

        return context.Modules.FirstOrDefault(x => x.Name.Trim().Equals(cleanName, StringComparison.OrdinalIgnoreCase));
    }

    // a prova do ajuste: toda pasta ou arquivo citado tem que existir no checkout
    private static bool PathsExist(string codePath, IReadOnlyCollection<string> paths)
    {
        if (paths.Count == 0)
            return false;

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(codePath)) + Path.DirectorySeparatorChar;

        foreach (var path in paths)
        {
            var fullPath = Path.GetFullPath(Path.Combine(root, path.TrimStart('/', '\\')));

            // caminho com .. nao pode apontar pra fora do repositorio, e a raiz inteira nao prova nada
            if (!fullPath.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                return false;

            if (!File.Exists(fullPath) && !Directory.Exists(fullPath))
                return false;
        }

        return true;
    }

    private static string FormatModule(RepositoryModule module)
    {
        return $"{module.Description}\nPastas: {string.Join(", ", module.Paths)}";
    }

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
