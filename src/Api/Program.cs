using Api.Data;
using Api.Features.Applications;
using Api.Features.Candidates;
using Api.Features.Recruiters;
using Api.Features.SampleData;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Render tells the app which port to use in PORT
var port = Environment.GetEnvironmentVariable("PORT") ?? "8080";
builder.WebHost.UseUrls($"http://*:{port}");

// No retrying execution strategy: writes use explicit transactions
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();

    // Recruiters are never edited, so having none means the database is empty
    if (!await db.Recruiters.AnyAsync())
    {
        await SampleDataFile.Add(db);
        await db.SaveChangesAsync();
    }
}

// The built Angular app lives in wwwroot
app.UseDefaultFiles();
app.UseStaticFiles();

// Does not touch the database, so uptime pings don't keep it awake
app.MapGet("/health", () => Results.Ok());

app.MapGet("/api/recruiters", ListRecruiters.Handle);
app.MapGet("/api/candidates", ListCandidates.Handle);
app.MapGet("/api/candidates/{id}", GetCandidateProfile.Handle);
app.MapGet("/api/candidates/{id}/openings", ListCandidateOpenings.Handle);
app.MapPut("/api/candidates/{id}/summary", SaveSummary.Handle);
app.MapPost("/api/candidates/{id}/applications", AddApplication.Handle);
app.MapPost("/api/applications/{id}/present", PresentApplication.Handle);
app.MapPost("/api/applications/{id}/withdraw", WithdrawApplication.Handle);
app.MapPost("/api/sample-data/reset", ResetSampleData.Handle);

// Unknown API paths are 404; any other unknown path is an Angular route
app.Map("/api/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html");

app.Run();
