using AgenteDocumentacao.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AgenteDocumentacao.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<PushEvent> PushEvents => Set<PushEvent>();
    public DbSet<CommitQueue> CommitQueue => Set<CommitQueue>();

    //Add aqui DbSets de novas entidades que forem criadas

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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

        modelBuilder.Entity<CommitQueue>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.CommitSha).HasMaxLength(40).IsRequired();
            e.Property(x => x.AuthorName).HasMaxLength(200);
            e.Property(x => x.AuthorEmail).HasMaxLength(320);

            e.HasOne(x => x.PushEvent)
                .WithMany(p => p.Commits)
                .HasForeignKey(x => x.PushEventId)
                .OnDelete(DeleteBehavior.Cascade);

            // um commit entra na fila uma vez so, venha de qual push vier
            // (com mais de um repositorio isso vira (RepositoryId, CommitSha))
            e.HasIndex(x => x.CommitSha).IsUnique();

            // usado pelo BackgroundService pra pegar o proximo da fila
            e.HasIndex(x => new { x.Status, x.CreatedAt });
        });
    }
}
