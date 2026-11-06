using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

public class RepositorySettings
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    public string Branch { get; set; } = "main";

    /// <summary>Repositorio inativo tem os pushes ignorados.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Token de acesso a esse repositorio. Obrigatorio com provider de CLI, que clona o repositorio com ele.</summary>
    public string? GitHubToken { get; set; }

    public string? GitHubWebhookSecret { get; set; }

    public AiProvider AiProvider { get; set; } = AiProvider.ClaudeCli;
    public string? AiModel { get; set; }

    public DateTime UpdatedAt { get; set; }
}
