using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Recruiter> Recruiters => Set<Recruiter>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Opening> Openings => Set<Opening>();
    public DbSet<Candidate> Candidates => Set<Candidate>();
    public DbSet<Application> Applications => Set<Application>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Recruiter>(entity =>
        {
            entity.ToTable("recruiters");
            entity.Property(r => r.Id).HasColumnName("id");
            entity.Property(r => r.Name).HasColumnName("name");
        });

        modelBuilder.Entity<Client>(entity =>
        {
            entity.ToTable("clients");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.Name).HasColumnName("name");
        });

        modelBuilder.Entity<Opening>(entity =>
        {
            entity.ToTable("openings");
            entity.Property(o => o.Id).HasColumnName("id");
            entity.Property(o => o.ClientId).HasColumnName("client_id");
            entity.Property(o => o.Title).HasColumnName("title");
            entity.Property(o => o.Status).HasColumnName("status").HasConversion(
                status => status.ToString().ToLowerInvariant(),
                text => Enum.Parse<OpeningStatus>(text, true));
            entity.HasOne<Client>().WithMany().HasForeignKey(o => o.ClientId);
        });

        modelBuilder.Entity<Candidate>(entity =>
        {
            entity.ToTable("candidates");
            entity.Property(c => c.Id).HasColumnName("id");
            entity.Property(c => c.Name).HasColumnName("name");
            entity.Property(c => c.Role).HasColumnName("role");
            entity.Property(c => c.Summary).HasColumnName("summary");
        });

        modelBuilder.Entity<Application>(entity =>
        {
            entity.ToTable("applications");
            entity.Property(a => a.Id).HasColumnName("id");
            entity.Property(a => a.CandidateId).HasColumnName("candidate_id");
            entity.Property(a => a.OpeningId).HasColumnName("opening_id");
            entity.Property(a => a.Status).HasColumnName("status").HasConversion(
                status => status.ToString().ToLowerInvariant(),
                text => Enum.Parse<ApplicationStatus>(text, true));
            entity.Property(a => a.ChangedBy).HasColumnName("changed_by");
            entity.HasOne<Candidate>().WithMany().HasForeignKey(a => a.CandidateId);
            entity.HasOne<Opening>().WithMany().HasForeignKey(a => a.OpeningId);
            entity.HasOne<Recruiter>().WithMany().HasForeignKey(a => a.ChangedBy);

            // At most one application that is not withdrawn per candidate and opening
            entity.HasIndex(a => new { a.CandidateId, a.OpeningId })
                .IsUnique()
                .HasFilter("status <> 'withdrawn'")
                .HasDatabaseName("ux_applications_active");
        });
    }
}
