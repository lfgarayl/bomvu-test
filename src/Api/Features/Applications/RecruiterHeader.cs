using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Applications;

public static class RecruiterHeader
{
    // Null when X-Recruiter-Id is missing or is not a recruiter
    public static async Task<string?> RecruiterId(HttpRequest request, AppDbContext db)
    {
        var id = request.Headers["X-Recruiter-Id"].ToString();
        return await db.Recruiters.AnyAsync(r => r.Id == id) ? id : null;
    }
}
