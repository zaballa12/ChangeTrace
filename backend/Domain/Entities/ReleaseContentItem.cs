using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

public class ReleaseContentItem
{
    public int Id { get; set; }

    public int ReleaseContentId { get; set; }
    public ReleaseContent? ReleaseContent { get; set; }

    public ReleaseContentSection Section { get; set; }

    public ReleaseContentAudience Audience { get; set; }

    public string? Module { get; set; }

    public string Title { get; set; } = string.Empty;

    // vazio quando o item e so interno
    public string? CustomerText { get; set; }

    public string TechnicalText { get; set; } = string.Empty;

    public bool IsHighlight { get; set; }

    public int Position { get; set; }

    public ICollection<ReleaseContentItemCommit> Commits { get; set; } = new List<ReleaseContentItemCommit>();
}
