using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

public class ReleaseContentItem
{
    public int Id { get; set; }

    public int ReleaseId { get; set; }
    public Release? Release { get; set; }

    public ReleaseContentSection Section { get; set; }

    public ReleaseContentAudience Audience { get; set; }

    public string? Module { get; set; }

    public string Title { get; set; } = string.Empty;

    // vazio quando o item e so interno
    public string? CustomerText { get; set; }

    public string TechnicalText { get; set; } = string.Empty;

    public bool IsHighlight { get; set; }

    public int Position { get; set; }

    // numero do item na versao, pro time se referir a ele ("12 testado"); segue a ordem da tela
    public int Number { get; set; }

    public ICollection<ReleaseContentItemCommit> Commits { get; set; } = new List<ReleaseContentItemCommit>();
}
