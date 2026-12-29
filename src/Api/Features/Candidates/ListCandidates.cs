using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Candidates;

public record CandidateListItem(string Id, string Name, string Role);

public static class ListCandidates
{
    public static async Task<IResult> Handle(AppDbContext db, string? search, string? page)
    {
        if (!Paging.TryReadPage(page, out var number)) return Refusals.InvalidRequest("page");

        var candidates = db.Candidates.AsNoTracking();
        if (!string.IsNullOrEmpty(search))
        {
            // Contains is literal: EF escapes % and _ in the text searched for
            var term = search.Trim().ToLowerInvariant();
            candidates = candidates.Where(c => c.Name.ToLower().Contains(term) || c.Role.ToLower().Contains(term));
        }

        var total = await candidates.CountAsync();
        var items = await candidates
            .OrderBy(c => c.Name).ThenBy(c => c.Id)
            .Skip((number - 1) * Paging.Size).Take(Paging.Size)
            .Select(c => new CandidateListItem(c.Id, c.Name, c.Role))
            .ToListAsync();

        return Results.Ok(new Page<CandidateListItem>(items, total));
    }
}
