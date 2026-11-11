namespace ChangeTrace.Api.Domain.Entities;

public class ReleaseContentItemCommit
{
    public int ReleaseContentItemId { get; set; }
    public ReleaseContentItem? ReleaseContentItem { get; set; }

    public int CommitId { get; set; }
    public Commit? Commit { get; set; }
}
