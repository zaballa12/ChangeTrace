using ChangeTrace.Api.Domain.Enums;

namespace ChangeTrace.Api.Domain.Entities;

/// <summary>
/// Configuracao de funcionamento de um repositorio. Relacao 1:1 com Repository:
/// o Repository e o cadastro, aqui fica como ele deve ser processado.
/// </summary>
public class RepositorySettings
{
    public int Id { get; set; }

    public int RepositoryId { get; set; }
    public Repository? Repository { get; set; }

    /// <summary>Branch monitorada. Cada repositorio pode acompanhar uma diferente.</summary>
    public string Branch { get; set; } = "main";

    /// <summary>Repositorio inativo tem os pushes ignorados.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Token de acesso a esse repositorio. Obrigatorio com provider de CLI, que clona o repositorio com ele.</summary>
    public string? GitHubToken { get; set; }

    /// <summary>Secret do webhook cadastrado nesse repositorio no GitHub.</summary>
    public string? GitHubWebhookSecret { get; set; }

    /// <summary>Provider de analise usado por este repositorio. Sempre preenchido.</summary>
    public AiProvider AiProvider { get; set; } = AiProvider.ClaudeCli;
    public string? AiModel { get; set; }

    /// <summary>Como as versoes deste repositorio sao marcadas. Manual: nada e detectado sozinho.</summary>
    public ReleaseSource ReleaseSource { get; set; } = ReleaseSource.Manual;

    /// <summary>Regex do nome da branch ou tag de versao (ex: ^\d+(\.\d+)+$). Vazio no Manual.</summary>
    public string? ReleasePattern { get; set; }

    public DateTime UpdatedAt { get; set; }
}
