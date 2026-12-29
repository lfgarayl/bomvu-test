using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Features.Applications;

public static class AddApplication
{
    public static async Task<IResult> Handle(AppDbContext db, string id, HttpRequest request)
    {
        var recruiterId = await RecruiterHeader.RecruiterId(request, db);
        if (recruiterId is null) return Refusals.UnknownRecruiter();

        var openingId = (await RequestBody.Read(request)).Text("openingId");
        if (openingId is null) return Refusals.InvalidRequest("openingId");

        await using var transaction = await db.Database.BeginTransactionAsync();

        var candidate = await db.Candidates.SingleOrDefaultAsync(c => c.Id == id);
        if (candidate is null) return Refusals.CandidateNotFound();

        var opening = await db.Openings.SingleOrDefaultAsync(o => o.Id == openingId);
        if (opening is null) return Refusals.OpeningNotFound();

        var client = await db.Clients.SingleAsync(c => c.Id == opening.ClientId);
        var applications = await db.ApplicationsOf(id).ToListAsync();

        var block = ApplicationRules.CanAdd(candidate, opening, client, applications);
        if (block is not null) return Refusals.Refused(block);

        var application = new Application
        {
            CandidateId = id,
            OpeningId = openingId,
            Status = ApplicationStatus.Draft,
            ChangedBy = recruiterId
        };
        db.Applications.Add(application);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException error)
            when (error.InnerException is PostgresException { ConstraintName: "ux_applications_active" })
        {
            // Another request inserted the same draft first
            return Refusals.Refused(ApplicationRules.AlreadyActive(candidate, opening, ApplicationStatus.Draft));
        }
        await transaction.CommitAsync();

        return Results.Json(new { application.Id }, statusCode: StatusCodes.Status201Created);
    }
}
