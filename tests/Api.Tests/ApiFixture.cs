using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Data;
using Api.Domain;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Tests;

public record RecruiterDto(string Id, string Name);
public record Page<T>(List<T> Items, int Total);
public record CandidateListItem(string Id, string Name, string Role);
public record CandidateProfile(string Id, string Name, string Role, string Summary, List<ApplicationItem> Applications);
public record ApplicationItem(string Id, string OpeningTitle, string ClientName, string Status, string? ChangedBy, Block? PresentBlock);
public record OpeningItem(string Id, string Title, string ClientName, Block? AddBlock);
public record Created(string Id);

// One app on the real test database, shared by the API tests
public sealed class ApiFixture : IAsyncLifetime
{
    private WebApplicationFactory<Program>? app;
    private HttpClient? client;

    public HttpClient Client => client ??= (app = CreateApp()).CreateClient();

    // Other tests may have left their own data in the database
    public Task InitializeAsync() => DeleteDatabase();

    public Task DisposeAsync()
    {
        app?.Dispose();
        return Task.CompletedTask;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("TEST_CONNECTION_STRING")
        ?? throw new InvalidOperationException("Set TEST_CONNECTION_STRING. Its database is deleted by the tests.");

    public static WebApplicationFactory<Program> CreateApp() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:Default", ConnectionString));

    public static AppDbContext Database() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

    public static async Task DeleteDatabase()
    {
        await using var db = Database();
        await db.Database.EnsureDeletedAsync();
        NpgsqlConnection.ClearAllPools();
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFixture>;

// Every test starts from the sample data
public abstract class ApiTest(ApiFixture fixture) : IAsyncLifetime
{
    protected HttpClient Client => fixture.Client;

    public async Task InitializeAsync() => await Client.Reset().ShouldBe(HttpStatusCode.NoContent);

    public Task DisposeAsync() => Task.CompletedTask;
}

public static class ApiCalls
{
    public const string Dana = "r1";
    public const string Omar = "r2";

    public static Task<HttpResponseMessage> Reset(this HttpClient client) =>
        client.PostAsync("/api/sample-data/reset", null);

    public static Task<HttpResponseMessage> Add(this HttpClient client, string candidateId, string openingId, string? recruiter = Dana) =>
        client.Change($"/api/candidates/{candidateId}/applications", new { openingId }, recruiter);

    public static Task<HttpResponseMessage> Present(this HttpClient client, string applicationId, string? recruiter = Dana) =>
        client.Change($"/api/applications/{applicationId}/present", null, recruiter);

    public static Task<HttpResponseMessage> Withdraw(this HttpClient client, string applicationId, string expectedStatus, string? recruiter = Dana) =>
        client.Change($"/api/applications/{applicationId}/withdraw", new { expectedStatus }, recruiter);

    public static Task<HttpResponseMessage> Change(this HttpClient client, string path, object? body, string? recruiter = Dana)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (recruiter is not null) request.Headers.Add("X-Recruiter-Id", recruiter);
        return client.SendAsync(request);
    }

    public static Task<HttpResponseMessage> SaveSummary(this HttpClient client, string candidateId, string summary, string previousSummary) =>
        client.PutAsJsonAsync($"/api/candidates/{candidateId}/summary", new { summary, previousSummary });

    public static async Task<T> Read<T>(this HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    public static Task<CandidateProfile> Profile(this HttpClient client, string candidateId) =>
        client.Read<CandidateProfile>($"/api/candidates/{candidateId}");

    public static async Task<List<OpeningItem>> Openings(this HttpClient client, string candidateId) =>
        (await client.Read<Page<OpeningItem>>($"/api/candidates/{candidateId}/openings")).Items;

    public static async Task<Block?> AddBlock(this HttpClient client, string candidateId, string title) =>
        (await client.Openings(candidateId)).Single(o => o.Title == title).AddBlock;

    public static async Task<ApplicationItem> Application(this HttpClient client, string candidateId, string openingTitle) =>
        (await client.Profile(candidateId)).Applications.Single(a => a.OpeningTitle == openingTitle);

    public static async Task<string> ApplicationId(this HttpClient client, string candidateId, string openingTitle) =>
        (await client.Application(candidateId, openingTitle)).Id;

    public static async Task ShouldBe(this Task<HttpResponseMessage> request, HttpStatusCode status) =>
        Assert.Equal(status, (await request).StatusCode);

    // A refusal is a problem+json with the status and exactly this code, reason and fix
    public static async Task<JsonElement> ShouldBeRefused(
        this Task<HttpResponseMessage> request, HttpStatusCode status, string code, string reason, string fix)
    {
        var response = await request;
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, body.GetProperty("status").GetInt32());
        Assert.NotEmpty(body.GetProperty("title").GetString()!);
        Assert.Equal(
            new Block(code, reason, fix),
            new Block(
                body.GetProperty("code").GetString()!,
                body.GetProperty("reason").GetString()!,
                body.GetProperty("fix").GetString()!));
        return body;
    }
}

// The texts of docs/api-contract.md that several tests use
public static class Refusals
{
    public static readonly Block BookkeeperClosed =
        new("OPENING_CLOSED", "Bookkeeper is closed.", "Choose an open opening.");

    public static Block TomasReserved(string fix = "Withdraw the presented application for Customer Support Agent first.") =>
        new("RESERVED_FOR_OTHER_CLIENT", "Tomas Quill is reserved for Example Dental.", fix);

    public static readonly Block IvanHasADraft =
        new("ALREADY_ACTIVE", "Ivan Marsh already has a draft for Sales Representative.", "Use the existing application in this profile.");

    public static readonly Block NalediNeedsSummary =
        new("SUMMARY_REQUIRED", "Naledi Stone has no summary.", "Write a summary before presenting.");

    public static Task<JsonElement> ShouldBeRefused(this Task<HttpResponseMessage> request, Block block) =>
        request.ShouldBeRefused(HttpStatusCode.Conflict, block.Code, block.Reason, block.Fix);
}

// What is saved, read straight from the database
public static class SavedData
{
    // Summaries and applications: compare before and after to see that nothing was saved
    public static async Task<List<string>> Rows()
    {
        await using var db = ApiFixture.Database();
        var summaries = await db.Candidates.OrderBy(c => c.Id).ToListAsync();
        var applications = await db.Applications.OrderBy(a => a.Id).ToListAsync();
        return
        [
            .. summaries.Select(c => $"{c.Id} {c.Summary}"),
            .. applications.Select(a => $"{a.Id} {a.CandidateId} {a.OpeningId} {a.Status} {a.ChangedBy}")
        ];
    }

    public static async Task<string> Summary(string candidateId)
    {
        await using var db = ApiFixture.Database();
        return (await db.Candidates.SingleAsync(c => c.Id == candidateId)).Summary;
    }

    public static async Task<List<Application>> Applications(string candidateId, string openingId)
    {
        await using var db = ApiFixture.Database();
        return await db.Applications
            .Where(a => a.CandidateId == candidateId && a.OpeningId == openingId)
            .OrderBy(a => a.Status)
            .ToListAsync();
    }

    public static async Task ShouldEqualSampleData()
    {
        await using var db = ApiFixture.Database();

        Assert.Equal(
            ["r1 Dana", "r2 Omar"],
            (await db.Recruiters.OrderBy(r => r.Id).ToListAsync()).Select(r => $"{r.Id} {r.Name}"));
        Assert.Equal(
            ["c1 Example Dental", "c2 Example Roofing", "c3 Example Software"],
            (await db.Clients.OrderBy(c => c.Id).ToListAsync()).Select(c => $"{c.Id} {c.Name}"));
        Assert.Equal(
            [
                "o1 c1 Open Customer Support Agent",
                "o2 c1 Open Office Assistant",
                "o3 c2 Open Sales Representative",
                "o4 c3 Open Support Engineer",
                "o5 c2 Closed Bookkeeper"
            ],
            (await db.Openings.OrderBy(o => o.Id).ToListAsync()).Select(o => $"{o.Id} {o.ClientId} {o.Status} {o.Title}"));
        Assert.Equal(
            [
                "k1|Lucia Ferro|Customer support|Six years in phone and chat support.",
                "k2|Tomas Quill|Customer support|Led a support team of eight people.",
                "k3|Naledi Stone|Support engineer|",
                "k4|Ivan Marsh|Sales|Four years selling home services.",
                "k5|Carla Nube|Support engineer|Supports web apps and writes SQL.",
                "k6|Peter Vale|Sales and support|Worked in both sales and support."
            ],
            (await db.Candidates.OrderBy(c => c.Id).ToListAsync()).Select(c => $"{c.Id}|{c.Name}|{c.Role}|{c.Summary}"));
        Assert.Equal(
            ["k2 o1 Presented ", "k4 o3 Draft ", "k5 o4 Withdrawn ", "k6 o1 Draft ", "k6 o3 Draft "],
            (await db.Applications.OrderBy(a => a.CandidateId).ThenBy(a => a.OpeningId).ToListAsync())
                .Select(a => $"{a.CandidateId} {a.OpeningId} {a.Status} {a.ChangedBy}"));
    }
}
