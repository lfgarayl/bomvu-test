using Api.Data;
using Api.Domain;
using Api.Features.Applications;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Candidates;

public record CandidateProfile(
    string Id, string Name, string Role, string Summary, List<ApplicationItem> Applications);

public record ApplicationItem(
    Guid Id, string OpeningTitle, string ClientName, string Status, string? ChangedBy, Block? PresentBlock);

public static class GetCandidateProfile
{
    public static async Task<IResult> Handle(AppDbContext db, string id)
    {
        var candidate = await db.Candidates.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
        if (candidate is null) return Refusals.CandidateNotFound();

        var applications = await db.ApplicationsOf(id).AsNoTracking().ToListAsync();
        var recruiterNames = await db.Recruiters.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name);

        var items = applications
            .OrderBy(a => ListPosition(a.Application.Status))
            .ThenBy(a => a.Opening.Title)
            .ThenBy(a => a.Application.Id)
            .Select(a => new ApplicationItem(
                a.Application.Id,
                a.Opening.Title,
                a.Client.Name,
                a.Application.Status.ToString().ToLowerInvariant(),
                a.Application.ChangedBy is null ? null : recruiterNames[a.Application.ChangedBy],
                a.Application.Status == ApplicationStatus.Draft
                    ? ApplicationRules.CanPresent(candidate, a, applications)
                    : null))
            .ToList();

        return Results.Ok(new CandidateProfile(candidate.Id, candidate.Name, candidate.Role, candidate.Summary, items));
    }

    private static int ListPosition(ApplicationStatus status) => status switch
    {
        ApplicationStatus.Presented => 0,
        ApplicationStatus.Draft => 1,
        _ => 2
    };
}
