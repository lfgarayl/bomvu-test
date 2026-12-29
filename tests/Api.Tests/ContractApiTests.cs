using System.Net;
using Api.Domain;

namespace Api.Tests;

// Points of docs/api-contract.md that no scenario names
[Collection("api")]
public class ContractApiTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const string UnknownApplication = "00000000-0000-0000-0000-000000000000";

    [Fact]
    public async Task Recruiters_are_listed_by_name()
    {
        var recruiters = await Client.Read<List<RecruiterDto>>("/api/recruiters");

        Assert.Equal([new RecruiterDto("r1", "Dana"), new RecruiterDto("r2", "Omar")], recruiters);
    }

    [Fact]
    public async Task Candidates_are_listed_by_name_then_id()
    {
        await using (var db = ApiFixture.Database())
        {
            db.Candidates.Add(new Candidate { Id = "z2", Name = "Aaron Twin", Role = "Role" });
            db.Candidates.Add(new Candidate { Id = "z1", Name = "Aaron Twin", Role = "Role" });
            await db.SaveChangesAsync();
        }

        var page = await Client.Read<Page<CandidateListItem>>("/api/candidates");

        Assert.Equal(["z1", "z2", "k5", "k4", "k1", "k3", "k6", "k2"], page.Items.Select(c => c.Id));
    }

    [Fact]
    public async Task Candidate_pages_have_20_items_and_total_counts_all_matches()
    {
        await using (var db = ApiFixture.Database())
        {
            for (var i = 1; i <= 25; i++)
                db.Candidates.Add(new Candidate { Id = $"z{i:00}", Name = $"Zed {i:00}", Role = "Tester" });
            await db.SaveChangesAsync();
        }

        var first = await Client.Read<Page<CandidateListItem>>("/api/candidates?search=TESTER");
        var second = await Client.Read<Page<CandidateListItem>>("/api/candidates?search=TESTER&page=2");
        var below = await Client.Read<Page<CandidateListItem>>("/api/candidates?search=TESTER&page=0");

        Assert.Equal((20, 25), (first.Items.Count, first.Total));
        Assert.Equal(["z21", "z22", "z23", "z24", "z25"], second.Items.Select(c => c.Id));
        Assert.Equal(25, second.Total);
        Assert.Equal(first.Items, below.Items);
    }

    [Fact]
    public async Task Openings_are_listed_open_first_then_title()
    {
        var page = await Client.Read<Page<OpeningItem>>("/api/candidates/k1/openings");

        Assert.Equal(
            [
                ("o1", "Customer Support Agent", "Example Dental"),
                ("o2", "Office Assistant", "Example Dental"),
                ("o3", "Sales Representative", "Example Roofing"),
                ("o4", "Support Engineer", "Example Software"),
                ("o5", "Bookkeeper", "Example Roofing")
            ],
            page.Items.Select(o => (o.Id, o.Title, o.ClientName)));
        Assert.Equal(5, page.Total);
    }

    [Fact]
    public async Task Openings_search_ignores_case()
    {
        var page = await Client.Read<Page<OpeningItem>>("/api/candidates/k1/openings?search=SUPPORT");

        Assert.Equal(["Customer Support Agent", "Support Engineer"], page.Items.Select(o => o.Title));
        Assert.Equal(2, page.Total);
    }

    [Fact]
    public async Task Openings_search_also_matches_the_client()
    {
        var page = await Client.Read<Page<OpeningItem>>("/api/candidates/k1/openings?search=roofing%20");

        Assert.Equal(["Sales Representative", "Bookkeeper"], page.Items.Select(o => o.Title));
    }

    [Fact]
    public async Task Opening_pages_have_20_items_and_total_counts_all_matches()
    {
        await using (var db = ApiFixture.Database())
        {
            for (var i = 1; i <= 20; i++)
                db.Openings.Add(new Opening { Id = $"z{i:00}", ClientId = "c1", Title = $"Zed {i:00}" });
            await db.SaveChangesAsync();
        }

        var first = await Client.Read<Page<OpeningItem>>("/api/candidates/k2/openings");
        var second = await Client.Read<Page<OpeningItem>>("/api/candidates/k2/openings?page=2");
        var below = await Client.Read<Page<OpeningItem>>("/api/candidates/k2/openings?page=-1");

        Assert.Equal((20, 25), (first.Items.Count, first.Total));
        Assert.Equal(["Zed 17", "Zed 18", "Zed 19", "Zed 20", "Bookkeeper"], second.Items.Select(o => o.Title));
        Assert.Equal(25, second.Total);
        Assert.Equal(first.Items, below.Items);
    }

    [Fact]
    public async Task Profile_applications_are_listed_presented_draft_withdrawn_then_title()
    {
        await Client.Withdraw(await Client.ApplicationId("k6", "Customer Support Agent"), "draft")
            .ShouldBe(HttpStatusCode.NoContent);
        await Client.Add("k6", "o4").ShouldBe(HttpStatusCode.Created);
        await Client.Add("k6", "o2").ShouldBe(HttpStatusCode.Created);
        await Client.Present(await Client.ApplicationId("k6", "Support Engineer")).ShouldBe(HttpStatusCode.NoContent);

        var profile = await Client.Profile("k6");

        Assert.Equal(
            [
                ("Support Engineer", "presented"),
                ("Office Assistant", "draft"),
                ("Sales Representative", "draft"),
                ("Customer Support Agent", "withdrawn")
            ],
            profile.Applications.Select(a => (a.OpeningTitle, a.Status)));
    }

    [Fact]
    public async Task Profile_applications_with_the_same_status_and_title_are_listed_by_id()
    {
        await using (var db = ApiFixture.Database())
        {
            foreach (var last in new[] { 2, 1 })
            {
                db.Applications.Add(new Application
                {
                    Id = Guid.Parse($"00000000-0000-0000-0000-00000000000{last}"),
                    CandidateId = "k5",
                    OpeningId = "o4",
                    Status = ApplicationStatus.Withdrawn
                });
            }
            await db.SaveChangesAsync();
        }

        var ids = (await Client.Profile("k5")).Applications.Select(a => a.Id).ToList();

        Assert.Equal(3, ids.Count);
        Assert.Equal(ids.Order(StringComparer.Ordinal), ids);
    }

    [Theory]
    [InlineData("GET", "/api/candidates/k99")]
    [InlineData("GET", "/api/candidates/k99/openings")]
    [InlineData("PUT", "/api/candidates/k99/summary")]
    [InlineData("POST", "/api/candidates/k99/applications")]
    public async Task Unknown_candidate_is_404(string method, string path)
    {
        var before = await SavedData.Rows();
        var request = method switch
        {
            "GET" => Client.GetAsync(path),
            "PUT" => Client.SaveSummary("k99", "Text", ""),
            _ => Client.Change(path, new { openingId = "o1" })
        };

        await request.ShouldBeRefused(HttpStatusCode.NotFound, "CANDIDATE_NOT_FOUND",
            "This candidate no longer exists.", "Go back to the candidate list.");

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Unknown_opening_is_404()
    {
        var before = await SavedData.Rows();

        await Client.Add("k1", "o99").ShouldBeRefused(HttpStatusCode.NotFound, "OPENING_NOT_FOUND",
            "This opening no longer exists.", "Reload the page.");

        Assert.Equal(before, await SavedData.Rows());
    }

    [Theory]
    [InlineData("present")]
    [InlineData("withdraw")]
    public async Task Unknown_application_is_404(string action)
    {
        var request = action == "present"
            ? Client.Present(UnknownApplication)
            : Client.Withdraw(UnknownApplication, "draft");

        await request.ShouldBeRefused(HttpStatusCode.NotFound, "APPLICATION_NOT_FOUND",
            "This application no longer exists.", "Check the current applications.");
    }

    [Fact]
    public async Task Recruiter_header_is_checked_first()
    {
        await Client.Present(UnknownApplication, recruiter: null).ShouldBeRefused(
            HttpStatusCode.BadRequest, "UNKNOWN_RECRUITER",
            "No valid recruiter was sent.", "Choose a recruiter in the menu.");
    }

    [Fact]
    public async Task Missing_openingId_is_an_invalid_request()
    {
        var before = await SavedData.Rows();

        await Client.Change("/api/candidates/k1/applications", new { }).ShouldBeRefused(
            HttpStatusCode.BadRequest, "INVALID_REQUEST",
            "The request is missing or has an invalid openingId.", "Reload the page and try again.");

        Assert.Equal(before, await SavedData.Rows());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("withdrawn")]
    [InlineData("banana")]
    public async Task Bad_expectedStatus_is_an_invalid_request(string? expectedStatus)
    {
        var id = await Client.ApplicationId("k4", "Sales Representative");
        var before = await SavedData.Rows();

        await Client.Change($"/api/applications/{id}/withdraw", new { expectedStatus }).ShouldBeRefused(
            HttpStatusCode.BadRequest, "INVALID_REQUEST",
            "The request is missing or has an invalid expectedStatus.", "Reload the page and try again.");

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Withdraw_order_already_withdrawn_comes_before_status_changed()
    {
        var id = await Client.ApplicationId("k5", "Support Engineer");

        await Client.Withdraw(id, "presented").ShouldBeRefused(new Block(
            "ALREADY_WITHDRAWN", "This application is already withdrawn.", "Add the candidate again if needed."));
    }
}
