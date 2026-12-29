using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;

// All tests share one database, so they run one at a time
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Api.Tests;

public class ActiveApplicationIndexTests
{
    [Theory]
    [InlineData(ApplicationStatus.Draft)]
    [InlineData(ApplicationStatus.Presented)]
    public async Task A_second_active_application_is_rejected(ApplicationStatus first)
    {
        await using var db = await CreateDatabase();
        db.Applications.Add(NewApplication(first));
        await db.SaveChangesAsync();

        db.Applications.Add(NewApplication(ApplicationStatus.Draft));

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Contains("ux_applications_active", error.InnerException!.Message);
    }

    [Fact]
    public async Task A_new_draft_is_accepted_after_a_withdrawn_application()
    {
        await using var db = await CreateDatabase();
        db.Applications.Add(NewApplication(ApplicationStatus.Withdrawn));
        db.Applications.Add(NewApplication(ApplicationStatus.Draft));

        await db.SaveChangesAsync();

        Assert.Equal(2, await db.Applications.CountAsync());
    }

    // An empty test database, built by the real migrations, with one candidate and one opening
    private static async Task<AppDbContext> CreateDatabase()
    {
        var connectionString = Environment.GetEnvironmentVariable("TEST_CONNECTION_STRING")
            ?? throw new InvalidOperationException("Set TEST_CONNECTION_STRING. Its database is deleted by the tests.");

        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();

        db.Clients.Add(new Client { Id = "c1", Name = "Client" });
        db.Openings.Add(new Opening { Id = "o1", ClientId = "c1", Title = "Opening" });
        db.Candidates.Add(new Candidate { Id = "k1", Name = "Candidate", Role = "Role" });
        await db.SaveChangesAsync();
        return db;
    }

    private static Application NewApplication(ApplicationStatus status) =>
        new() { CandidateId = "k1", OpeningId = "o1", Status = status };
}
