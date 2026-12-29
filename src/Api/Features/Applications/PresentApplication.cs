using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Applications;

public static class PresentApplication
{
    public static async Task<IResult> Handle(AppDbContext db, string id, HttpRequest request)
    {
        var recruiterId = await RecruiterHeader.RecruiterId(request, db);
        if (recruiterId is null) return Refusals.UnknownRecruiter();

        if (!Guid.TryParse(id, out var applicationId)) return Refusals.ApplicationNotFound();

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Only to know which candidate to lock; what is decided on is read after the lock
        var candidateId = await db.Applications
            .Where(a => a.Id == applicationId)
            .Select(a => a.CandidateId)
            .SingleOrDefaultAsync();
        if (candidateId is null) return Refusals.ApplicationNotFound();
        await db.LockCandidate(candidateId);

        var applications = await db.ApplicationsOf(candidateId).ToListAsync();
        var application = applications.SingleOrDefault(a => a.Application.Id == applicationId);
        if (application is null) return Refusals.ApplicationNotFound();
        var candidate = await db.Candidates.SingleAsync(c => c.Id == candidateId);

        var block = ApplicationRules.CanPresent(candidate, application, applications);
        if (block is not null) return Refusals.Refused(block);

        application.Application.Status = ApplicationStatus.Presented;
        application.Application.ChangedBy = recruiterId;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }
}
