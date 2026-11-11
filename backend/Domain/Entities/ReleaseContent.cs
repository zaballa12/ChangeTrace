using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

public class ReleaseContent
{
    public int Id { get; set; }

    public int ReleaseId { get; set; }
    public Release? Release { get; set; }

    public ReleaseContentStatus Status { get; set; } = ReleaseContentStatus.Pending;

    public string? ErrorMessage { get; set; }

    // quantos commits a release tinha ao gerar: se mudar depois, o conteudo esta desatualizado
    public int CommitCount { get; set; }

    public AiProvider? Provider { get; set; }

    public string? Model { get; set; }

    public DateTime RequestedAt { get; set; }

    public DateTime? GeneratedAt { get; set; }

    public ICollection<ReleaseContentItem> Items { get; set; } = new List<ReleaseContentItem>();
}
