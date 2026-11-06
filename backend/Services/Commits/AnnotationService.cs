using ChangeTrace.Api.Api.Dtos;
using ChangeTrace.Api.Data;
using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Services.Commits;

public interface IAnnotationService
{
    /// <summary>Anotacoes do commit, da mais recente pra mais antiga.</summary>
    Task<IReadOnlyList<CommitAnnotationResponse>> ListAsync(int commitId, CancellationToken cancellationToken);

    Task<CommitAnnotationResponse> CreateAsync(
        int commitId, CreateAnnotationRequest request, CancellationToken cancellationToken);

    Task<CommitAnnotationResponse> UpdateAsync(
        int id, UpdateAnnotationRequest request, CancellationToken cancellationToken);

    Task DeleteAsync(int id, CancellationToken cancellationToken);
}

/// <summary>Regras e gravacoes das anotacoes que as pessoas fazem nos commits.</summary>
public sealed class AnnotationService : IAnnotationService
{
    private readonly AppDbContext _db;

    public AnnotationService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<CommitAnnotationResponse>> ListAsync(
        int commitId, CancellationToken cancellationToken)
    {
        await EnsureCommitExistsAsync(commitId, cancellationToken);

        var annotations = await _db.CommitAnnotations
            .AsNoTracking()
            .Where(x => x.CommitId == commitId)
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var response = new List<CommitAnnotationResponse>();

        foreach (var annotation in annotations)
        {
            response.Add(CommitAnnotationResponse.From(annotation));
        }

        return response;
    }

    public async Task<CommitAnnotationResponse> CreateAsync(
        int commitId, CreateAnnotationRequest request, CancellationToken cancellationToken)
    {
        await EnsureCommitExistsAsync(commitId, cancellationToken);

        var annotation = new CommitAnnotation
        {
            CommitId = commitId,
            Content = request.Content,
            Author = request.Author,
            CreatedAt = DateTime.UtcNow
        };

        _db.CommitAnnotations.Add(annotation);
        await _db.SaveChangesAsync(cancellationToken);

        return CommitAnnotationResponse.From(annotation);
    }

    public async Task<CommitAnnotationResponse> UpdateAsync(
        int id, UpdateAnnotationRequest request, CancellationToken cancellationToken)
    {
        var annotation = await FindAsync(id, cancellationToken);

        annotation.Content = request.Content;
        annotation.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);

        return CommitAnnotationResponse.From(annotation);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        var annotation = await FindAsync(id, cancellationToken);

        _db.CommitAnnotations.Remove(annotation);
        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <exception cref="NotFoundException">Commit inexistente.</exception>
    private async Task EnsureCommitExistsAsync(int commitId, CancellationToken cancellationToken)
    {
        var commitExiste = await _db.Commits.AnyAsync(x => x.Id == commitId, cancellationToken);

        if (!commitExiste)
        {
            throw new NotFoundException($"Commit {commitId} não encontrado.");
        }
    }

    /// <exception cref="NotFoundException">Anotacao inexistente.</exception>
    private async Task<CommitAnnotation> FindAsync(int id, CancellationToken cancellationToken)
    {
        var annotation = await _db.CommitAnnotations.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (annotation == null)
        {
            throw new NotFoundException($"Anotação {id} não encontrada.");
        }

        return annotation;
    }
}
