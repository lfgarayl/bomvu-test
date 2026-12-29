using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.SampleData;

public static class ResetSampleData
{
    public static async Task<IResult> Handle(AppDbContext db)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockAllCandidates();

        // Rows that point to others are deleted first
        await db.Applications.ExecuteDeleteAsync();
        await db.Candidates.ExecuteDeleteAsync();
        await db.Openings.ExecuteDeleteAsync();
        await db.Clients.ExecuteDeleteAsync();
        await db.Recruiters.ExecuteDeleteAsync();

        await SampleDataFile.Add(db);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }
}
