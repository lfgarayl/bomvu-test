using Api.Data;
using Api.Domain;
using Api.Features.Applications;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Candidates;

public record OpeningItem(string Id, string Title, string ClientName, Block? AddBlock);

public static class ListCandidateOpenings
{
    public static async Task<IResult> Handle(AppDbContext db, string id, string? search, string? page)
    {
        if (!Paging.TryReadPage(page, out var number)) return Refusals.InvalidRequest("page");

        var candidate = await db.Candidates.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id);
        if (candidate is null) return Refusals.CandidateNotFound();

        var openings =
            from opening in db.Openings.AsNoTracking()
            join client in db.Clients on opening.ClientId equals client.Id
            select new { Opening = opening, Client = client };
        if (!string.IsNullOrEmpty(search))
        {
            var term = search.Trim().ToLowerInvariant();
            openings = openings.Where(o =>
                o.Opening.Title.ToLower().Contains(term) || o.Client.Name.ToLower().Contains(term));
        }

        var total = await openings.CountAsync();
        var pageOfOpenings = await openings
            .OrderBy(o => o.Opening.Status != OpeningStatus.Open)
            .ThenBy(o => o.Opening.Title)
            .ThenBy(o => o.Opening.Id)
            .Skip((number - 1) * Paging.Size).Take(Paging.Size)
            .ToListAsync();

        // Loaded once for the whole page, then every opening is decided in memory
        var applications = await db.ApplicationsOf(id).AsNoTracking().ToListAsync();
        var items = pageOfOpenings
            .Select(o => new OpeningItem(
                o.Opening.Id,
                o.Opening.Title,
                o.Client.Name,
                ApplicationRules.CanAdd(candidate, o.Opening, o.Client, applications)))
            .ToList();

        return Results.Ok(new Page<OpeningItem>(items, total));
    }
}
