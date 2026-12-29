using Api.Data;
using Api.Domain;

namespace Api.Features.Applications;

public static class ApplicationQueries
{
    // The candidate's applications with what the rules need to decide
    public static IQueryable<ApplicationDetails> ApplicationsOf(this AppDbContext db, string candidateId) =>
        from application in db.Applications
        join opening in db.Openings on application.OpeningId equals opening.Id
        join client in db.Clients on opening.ClientId equals client.Id
        where application.CandidateId == candidateId
        select new ApplicationDetails(application, opening, client);
}
