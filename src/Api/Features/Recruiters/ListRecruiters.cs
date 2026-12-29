using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Recruiters;

public static class ListRecruiters
{
    public static async Task<IResult> Handle(AppDbContext db) =>
        Results.Ok(await db.Recruiters.AsNoTracking().OrderBy(r => r.Name).ToListAsync());
}
