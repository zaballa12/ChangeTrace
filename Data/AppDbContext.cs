using AgenteDocumentacao.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Settings> Settings => Set<Settings>();
    public DbSet<PushEvent> PushEvents => Set<PushEvent>();
    public DbSet<Commit> Commits => Set<Commit>();
    public DbSet<CommitFile> CommitFiles => Set<CommitFile>();
    public DbSet<CommitAnalysis> CommitAnalyses => Set<CommitAnalysis>();
    public DbSet<CommitModule> CommitModules => Set<CommitModule>();
    public DbSet<CommitAnnotation> CommitAnnotations => Set<CommitAnnotation>();

    //Add aqui DbSets de novas entidades que forem criadas

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Settings>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.GitHubOwner).HasMaxLength(200);
            e.Property(x => x.GitHubRepo).HasMaxLength(200);
            e.Property(x => x.GitHubBranch).HasMaxLength(200);
            e.Property(x => x.GitHubToken).HasMaxLength(500);
            e.Property(x => x.GitHubWebhookSecret).HasMaxLength(500);
            e.Property(x => x.AnalysisProvider).HasMaxLength(50);
            e.Property(x => x.AnalysisModel).HasMaxLength(100);

            // linha unica, criada junto com a tabela
            e.HasData(new Settings
            {
                Id = 1,
                GitHubOwner = "zaballa12",
                GitHubRepo = "FileOrganizer",
                GitHubBranch = "main",
                QueuePollingSeconds = 10,
                UpdatedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        });

        modelBuilder.Entity<PushEvent>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.RepositoryName).HasMaxLength(200);
            e.Property(x => x.RepositoryFullName).HasMaxLength(400);
            e.Property(x => x.Ref).HasMaxLength(400);
            e.Property(x => x.BeforeSha).HasMaxLength(40);
            e.Property(x => x.AfterSha).HasMaxLength(40);
            e.Property(x => x.PusherName).HasMaxLength(200);
            e.Property(x => x.SenderLogin).HasMaxLength(200);

            e.HasIndex(x => x.ReceivedAt);
            e.HasIndex(x => x.RepositoryFullName);
        });

        modelBuilder.Entity<Commit>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CommitSha).HasMaxLength(40).IsRequired();
            e.Property(x => x.AuthorName).HasMaxLength(200);
            e.Property(x => x.AuthorEmail).HasMaxLength(320);

            e.HasOne(x => x.PushEvent)
                .WithMany(p => p.Commits)
                .HasForeignKey(x => x.PushEventId)
                .OnDelete(DeleteBehavior.Cascade);

            // um commit entra uma vez so, venha de qual push vier
            // (com mais de um repositorio isso vira (RepositoryId, CommitSha))
            e.HasIndex(x => x.CommitSha).IsUnique();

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
            e.Property(x => x.Provider).HasMaxLength(50).IsRequired();
            e.Property(x => x.Model).HasMaxLength(100);
            e.Property(x => x.Confidence).HasPrecision(3, 2);

            // uma analise por commit
            e.HasOne(x => x.Commit)
                .WithOne(c => c.Analysis)
                .HasForeignKey<CommitAnalysis>(x => x.CommitId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasIndex(x => x.CommitId).IsUnique();

            // dashboards filtram por criticidade e por tipo
            e.HasIndex(x => x.Criticality);
            e.HasIndex(x => x.ChangeType);
            e.HasIndex(x => x.IsBreakingChange);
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

        modelBuilder.Entity<CommitAnnotation>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.Content).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Author).HasMaxLength(200);

            e.HasOne(x => x.Commit)
                .WithMany(c => c.Annotations)
                .HasForeignKey(x => x.CommitId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
