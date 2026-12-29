using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Candidates;

public static class SaveSummary
{
    private const int MaxLength = 2000;

    public static async Task<IResult> Handle(AppDbContext db, string id, HttpRequest request)
    {
        var body = await RequestBody.Read(request);
        var summary = body.Text("summary")?.Trim();
        var previousSummary = body.Text("previousSummary");
        if (summary is null) return Refusals.InvalidRequest("summary");
        if (previousSummary is null) return Refusals.InvalidRequest("previousSummary");
        if (summary.Length > MaxLength) return Refusals.SummaryTooLong();

        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.LockCandidate(id);

        var candidate = await db.Candidates.SingleOrDefaultAsync(c => c.Id == id);
        if (candidate is null) return Refusals.CandidateNotFound();

        // The first save wins: this one must have started from what is stored now
        if (candidate.Summary != previousSummary) return Refusals.SummaryChanged(candidate.Summary);

        candidate.Summary = summary;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }
}
