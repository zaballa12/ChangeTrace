namespace ChangeTrace.Api.Domain.Entities;

public class CommitModule
{
    public int Id { get; set; }

    public int CommitAnalysisId { get; set; }
    public CommitAnalysis? CommitAnalysis { get; set; }

    public string ModuleName { get; set; } = string.Empty;
}
