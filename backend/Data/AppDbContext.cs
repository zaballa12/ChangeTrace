using ChangeTrace.Api.Domain.Entities;
using ChangeTrace.Api.Domain.Enums;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace ChangeTrace.Api.Data;

public class AppDbContext : DbContext
{
    private readonly IDataProtectionProvider _dataProtection;
    private readonly ILogger<AppDbContext> _logger;

    public AppDbContext(
        DbContextOptions<AppDbContext> options,
        IDataProtectionProvider dataProtection,
        ILogger<AppDbContext> logger)
        : base(options)
    {
        _dataProtection = dataProtection;
        _logger = logger;
    }

    public DbSet<Repository> Repositories => Set<Repository>();
    public DbSet<RepositorySettings> RepositorySettings => Set<RepositorySettings>();
    public DbSet<RepositoryContext> RepositoryContexts => Set<RepositoryContext>();
    public DbSet<RepositoryModule> RepositoryModules => Set<RepositoryModule>();
    public DbSet<RepositoryContextChange> RepositoryContextChanges => Set<RepositoryContextChange>();
    public DbSet<PushEvent> PushEvents => Set<PushEvent>();
    public DbSet<Commit> Commits => Set<Commit>();
    public DbSet<Release> Releases => Set<Release>();
    public DbSet<CommitFile> CommitFiles => Set<CommitFile>();
    public DbSet<CommitAnalysis> CommitAnalyses => Set<CommitAnalysis>();
    public DbSet<CommitModule> CommitModules => Set<CommitModule>();
    public DbSet<ReleaseContentItem> ReleaseContentItems => Set<ReleaseContentItem>();
    public DbSet<ReleaseContentItemCommit> ReleaseContentItemCommits => Set<ReleaseContentItemCommit>();
    public DbSet<Decision> Decisions => Set<Decision>();

    //Add aqui DbSets de novas entidades que forem criadas

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // pgvector: coluna de vetor pra busca por assunto no historico
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.Entity<Repository>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Owner).HasMaxLength(200).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(400).IsRequired();
            e.Property(x => x.IconContentType).HasMaxLength(100);

            // o webhook acha o repositorio por esse id
            // a convencao quebraria "GitHub" em git_hub
            e.Property(x => x.GitHubRepositoryId).HasColumnName("github_repository_id");
            e.HasIndex(x => x.GitHubRepositoryId).IsUnique();
        });

        modelBuilder.Entity<RepositorySettings>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Branch).HasMaxLength(200).IsRequired();
            // segredos cifrados no banco: o texto cifrado e maior que o original
            var secretConverter = new SecretConverter(
                _dataProtection.CreateProtector("ChangeTrace.RepositorySettings.Secrets"), _logger);

            e.Property(x => x.GitHubToken)
                .HasMaxLength(2000)
                .HasColumnName("github_token")
                .HasConversion(secretConverter);
            e.Property(x => x.GitHubWebhookSecret)
                .HasMaxLength(2000)
                .HasColumnName("github_webhook_secret")
                .HasConversion(secretConverter);
            e.Property(x => x.AiModel).HasMaxLength(100);

            // uma configuracao por repositorio
            e.HasOne(x => x.Repository)
                .WithOne(r => r.Settings)
                .HasForeignKey<RepositorySettings>(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.RepositoryId).IsUnique();
        });

        modelBuilder.Entity<RepositoryContext>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.MappingError).HasMaxLength(2000);
            e.Property(x => x.ReviewError).HasMaxLength(2000);

            // um contexto por repositorio
            e.HasOne(x => x.Repository)
                .WithOne(r => r.Context)
                .HasForeignKey<RepositoryContext>(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.RepositoryId).IsUnique();

            // o RepositoryMappingWorker procura os Pending
            e.HasIndex(x => x.MappingStatus);
        });

        modelBuilder.Entity<RepositoryModule>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);

            e.HasOne(x => x.RepositoryContext)
                .WithMany(c => c.Modules)
                .HasForeignKey(x => x.RepositoryContextId)
                .OnDelete(DeleteBehavior.Cascade);

            // nome repetido deixaria a classificacao ambigua
            e.HasIndex(x => new { x.RepositoryContextId, x.Name }).IsUnique();
        });

        modelBuilder.Entity<RepositoryContextChange>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Target).HasMaxLength(200).IsRequired();
            e.Property(x => x.After).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(2000);

            e.HasOne(x => x.Repository)
                .WithMany()
                .HasForeignKey(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.RepositoryId);
        });

        modelBuilder.Entity<PushEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Ref).HasMaxLength(400);
            e.Property(x => x.BeforeSha).HasMaxLength(40);
            e.Property(x => x.AfterSha).HasMaxLength(40);
            e.Property(x => x.PusherName).HasMaxLength(200);
            e.Property(x => x.SenderLogin).HasMaxLength(200);

            e.HasOne(x => x.Repository)
                .WithMany(r => r.PushEvents)
                .HasForeignKey(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.ReceivedAt);
        });

        modelBuilder.Entity<Release>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.TagName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Target).HasMaxLength(400);
            e.Property(x => x.Title).HasMaxLength(500);
            e.Property(x => x.AuthorLogin).HasMaxLength(200);
            e.Property(x => x.ContentError).HasMaxLength(2000);

            // a convencao quebraria "GitHub" em git_hub
            e.Property(x => x.GitHubReleaseId).HasColumnName("github_release_id");

            e.HasOne(x => x.Repository)
                .WithMany(r => r.Releases)
                .HasForeignKey(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            // excluir a versao principal solta os hotfixes dela, que voltam a ser versoes comuns
            e.HasOne(x => x.Parent)
                .WithMany()
                .HasForeignKey(x => x.ParentReleaseId)
                .OnDelete(DeleteBehavior.SetNull);

            // uma release por tag no repositorio, como no GitHub
            e.HasIndex(x => new { x.RepositoryId, x.TagName }).IsUnique();

            // o webhook acha a release pelo id do GitHub; rascunhos (sem id) nao conflitam
            e.HasIndex(x => x.GitHubReleaseId).IsUnique();

            // usado pelo ReleaseContentWorker pra pegar o proximo da fila
            e.HasIndex(x => x.ContentStatus);
        });

        modelBuilder.Entity<Commit>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CommitSha).HasMaxLength(40).IsRequired();
            e.Property(x => x.AuthorName).HasMaxLength(200);
            e.Property(x => x.AuthorEmail).HasMaxLength(320);
            e.Property(x => x.Tickets).HasMaxLength(200);

            e.HasOne(x => x.Repository)
                .WithMany(r => r.Commits)
                .HasForeignKey(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.PushEvent)
                .WithMany(p => p.Commits)
                .HasForeignKey(x => x.PushEventId)
                .OnDelete(DeleteBehavior.NoAction);

            // apagar a release devolve os commits pra "em desenvolvimento", sem apagar nada
            e.HasOne(x => x.Release)
                .WithMany(r => r.Commits)
                .HasForeignKey(x => x.ReleaseId)
                .OnDelete(DeleteBehavior.SetNull);

            // um commit entra uma vez so por repositorio, venha de qual push vier
            e.HasIndex(x => new { x.RepositoryId, x.CommitSha }).IsUnique();

            // usado pelo BackgroundService pra pegar o proximo da fila
            e.HasIndex(x => new { x.Status, x.CreatedAt });

            // dashboards filtram por periodo e por autor
            e.HasIndex(x => x.CommitTimestamp);
            e.HasIndex(x => x.AuthorName);
        });

        modelBuilder.Entity<CommitFile>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.FileName).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.PreviousFileName).HasMaxLength(1000);

            e.HasOne(x => x.Commit)
                .WithMany(c => c.Files)
                .HasForeignKey(x => x.CommitId)
                .OnDelete(DeleteBehavior.Cascade);

            // "arquivos mais alterados" agrupa por nome
            e.HasIndex(x => x.FileName);
        });

        modelBuilder.Entity<CommitAnalysis>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Summary).HasMaxLength(2000).IsRequired();
            e.Property(x => x.FunctionalImpact).HasMaxLength(2000);
            e.Property(x => x.TechnicalImpact).HasMaxLength(2000);
            e.Property(x => x.Location).HasMaxLength(500);
            e.Property(x => x.Model).HasMaxLength(100);
            e.Property(x => x.Confidence).HasPrecision(3, 2);
            e.Property(x => x.Embedding).HasColumnType("vector(1536)");

            // uma analise por commit
            e.HasOne(x => x.Commit)
                .WithOne(c => c.Analysis)
                .HasForeignKey<CommitAnalysis>(x => x.CommitId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.CommitId).IsUnique();

            // dashboards filtram por criticidade e por tipo
            e.HasIndex(x => x.Criticality);
            e.HasIndex(x => x.ChangeType);
        });

        modelBuilder.Entity<CommitModule>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.ModuleName).HasMaxLength(200).IsRequired();

            e.HasOne(x => x.CommitAnalysis)
                .WithMany(a => a.Modules)
                .HasForeignKey(x => x.CommitAnalysisId)
                .OnDelete(DeleteBehavior.Cascade);

            // "modulos mais alterados" agrupa por nome
            e.HasIndex(x => x.ModuleName);
        });

        modelBuilder.Entity<Decision>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(500).IsRequired();
            e.Property(x => x.Description).HasMaxLength(4000);
            e.Property(x => x.Module).HasMaxLength(200);
            e.Property(x => x.Embedding).HasColumnType("vector(1536)");

            e.HasOne(x => x.Repository)
                .WithMany()
                .HasForeignKey(x => x.RepositoryId)
                .OnDelete(DeleteBehavior.Cascade);

            // o commit some (repositorio reimportado): a decisao continua na linha do tempo
            e.HasOne(x => x.Commit)
                .WithMany()
                .HasForeignKey(x => x.CommitId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<ReleaseContentItem>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Module).HasMaxLength(200);
            e.Property(x => x.Title).HasMaxLength(300).IsRequired();
            e.Property(x => x.CustomerText).HasMaxLength(4000);
            e.Property(x => x.TechnicalText).HasMaxLength(4000).IsRequired();

            e.HasOne(x => x.Release)
                .WithMany(r => r.ContentItems)
                .HasForeignKey(x => x.ReleaseId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReleaseContentItemCommit>(e =>
        {
            e.HasKey(x => new { x.ReleaseContentItemId, x.CommitId });

            e.HasOne(x => x.ReleaseContentItem)
                .WithMany(i => i.Commits)
                .HasForeignKey(x => x.ReleaseContentItemId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Commit)
                .WithMany()
                .HasForeignKey(x => x.CommitId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
