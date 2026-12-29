using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Applications;

public static class WithdrawApplication
{
    public static async Task<IResult> Handle(AppDbContext db, string id, HttpRequest request)
    {
        var recruiterId = await RecruiterHeader.RecruiterId(request, db);
        if (recruiterId is null) return Refusals.UnknownRecruiter();

        ApplicationStatus? expectedStatus = (await RequestBody.Read(request)).Text("expectedStatus") switch
        {
            "draft" => ApplicationStatus.Draft,
            "presented" => ApplicationStatus.Presented,
            _ => null
        };
        if (expectedStatus is null) return Refusals.InvalidRequest("expectedStatus");

        if (!Guid.TryParse(id, out var applicationId)) return Refusals.ApplicationNotFound();

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Only to know which candidate to lock; what is decided on is read after the lock
        var candidateId = await db.Applications
            .Where(a => a.Id == applicationId)
            .Select(a => a.CandidateId)
            .SingleOrDefaultAsync();
        if (candidateId is null) return Refusals.ApplicationNotFound();
        await db.LockCandidate(candidateId);

        var application = await db.Applications.SingleOrDefaultAsync(a => a.Id == applicationId);
        if (application is null) return Refusals.ApplicationNotFound();

        var block = ApplicationRules.CanWithdraw(application, expectedStatus.Value);
        if (block is not null) return Refusals.Refused(block);

        application.Status = ApplicationStatus.Withdrawn;
        application.ChangedBy = recruiterId;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Results.NoContent();
    }
}
