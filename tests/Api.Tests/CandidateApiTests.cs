using System.Net;
using static Api.Tests.ApiCalls;

namespace Api.Tests;

// specs/candidates, except "Two saves at the same moment" and what only the screen shows
[Collection("api")]
public class CandidateApiTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const string LuciaSummary = "Six years in phone and chat support.";

    [Fact]
    public async Task Search_by_name()
    {
        var page = await Client.Read<Page<CandidateListItem>>("/api/candidates?search=lucia%20");

        Assert.Equal(new CandidateListItem("k1", "Lucia Ferro", "Customer support"), Assert.Single(page.Items));
        Assert.Equal(1, page.Total);
    }

    [Fact]
    public async Task Search_by_role()
    {
        var page = await Client.Read<Page<CandidateListItem>>("/api/candidates?search=sales");

        Assert.Equal(["Ivan Marsh", "Peter Vale"], page.Items.Select(c => c.Name));
        Assert.Equal(2, page.Total);
    }

    [Fact]
    public async Task No_matches()
    {
        var page = await Client.Read<Page<CandidateListItem>>("/api/candidates?search=zzz");

        Assert.Empty(page.Items);
        Assert.Equal(0, page.Total);
    }

    [Fact]
    public async Task Case_4_taken_to_the_summary()
    {
        await Client.Add("k3", "o4").ShouldBe(HttpStatusCode.Created);

        var draft = await Client.Application("k3", "Support Engineer");

        Assert.Equal("draft", draft.Status);
        Assert.Equal(Refusals.NalediNeedsSummary, draft.PresentBlock);
    }

    [Fact]
    public async Task Withdrawn_applications()
    {
        var profile = await Client.Profile("k5");

        Assert.Equal(("k5", "Carla Nube", "Support engineer", "Supports web apps and writes SQL."),
            (profile.Id, profile.Name, profile.Role, profile.Summary));
        var application = Assert.Single(profile.Applications);
        Assert.Equal(("Support Engineer", "Example Software", "withdrawn"),
            (application.OpeningTitle, application.ClientName, application.Status));
        Assert.Null(application.PresentBlock);
    }

    [Fact]
    public async Task Withdraw_a_draft()
    {
        var id = await Client.ApplicationId("k4", "Sales Representative");

        await Client.Withdraw(id, "draft").ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal("withdrawn", (await Client.Application("k4", "Sales Representative")).Status);
    }

    [Fact]
    public async Task Save()
    {
        await Client.Add("k3", "o4").ShouldBe(HttpStatusCode.Created);

        await Client.SaveSummary("k3", "  Three years in support.  ", "").ShouldBe(HttpStatusCode.NoContent);

        var profile = await Client.Profile("k3");
        Assert.Equal("Three years in support.", profile.Summary);
        Assert.Null(Assert.Single(profile.Applications).PresentBlock);
        Assert.Equal("Three years in support.", await SavedData.Summary("k3"));
    }

    [Fact]
    public async Task Only_spaces()
    {
        await Client.SaveSummary("k1", "     ", LuciaSummary).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal("", await SavedData.Summary("k1"));
        Assert.Equal("", (await Client.Profile("k1")).Summary);
    }

    [Fact]
    public async Task Too_long()
    {
        await Client.SaveSummary("k1", new string('a', 2001), LuciaSummary).ShouldBeRefused(
            HttpStatusCode.BadRequest, "SUMMARY_TOO_LONG",
            "The summary is longer than 2,000 characters.", "Shorten it.");

        Assert.Equal(LuciaSummary, await SavedData.Summary("k1"));
    }

    [Fact]
    public async Task Too_long_is_counted_after_trimming()
    {
        var longest = new string('a', 2000);

        await Client.SaveSummary("k1", $"  {longest}  ", LuciaSummary).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal(longest, await SavedData.Summary("k1"));
    }

    [Fact]
    public async Task Too_long_is_checked_before_changed()
    {
        await Client.SaveSummary("k1", new string('a', 2001), "An old summary.").ShouldBeRefused(
            HttpStatusCode.BadRequest, "SUMMARY_TOO_LONG",
            "The summary is longer than 2,000 characters.", "Shorten it.");

        Assert.Equal(LuciaSummary, await SavedData.Summary("k1"));
    }

    [Fact]
    public async Task Second_save_is_warned()
    {
        await Client.SaveSummary("k1", "Dana's summary.", LuciaSummary).ShouldBe(HttpStatusCode.NoContent);

        await ShouldBeWarned(Client.SaveSummary("k1", "Omar's summary.", LuciaSummary), "Dana's summary.");

        Assert.Equal("Dana's summary.", await SavedData.Summary("k1"));
    }

    [Fact]
    public async Task Save_again_after_the_warning()
    {
        await Client.SaveSummary("k1", "Dana's summary.", LuciaSummary).ShouldBe(HttpStatusCode.NoContent);
        await ShouldBeWarned(Client.SaveSummary("k1", "Omar's summary.", LuciaSummary), "Dana's summary.");

        await Client.SaveSummary("k1", "Omar's summary.", "Dana's summary.").ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal("Omar's summary.", await SavedData.Summary("k1"));
    }

    [Fact]
    public async Task Refresh_while_editing()
    {
        await Client.SaveSummary("k1", "Dana's summary.", LuciaSummary).ShouldBe(HttpStatusCode.NoContent);
        await Client.Add("k1", "o1", Omar).ShouldBe(HttpStatusCode.Created);

        await ShouldBeWarned(Client.SaveSummary("k1", "Omar's summary.", LuciaSummary), "Dana's summary.");

        Assert.Equal("Dana's summary.", await SavedData.Summary("k1"));
    }

    [Fact]
    public async Task Recorded_on_the_application()
    {
        var id = await Client.ApplicationId("k6", "Customer Support Agent");

        await Client.Present(id, Omar).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal("Omar", (await Client.Application("k6", "Customer Support Agent")).ChangedBy);
        Assert.Equal(Omar, Assert.Single(await SavedData.Applications("k6", "o1")).ChangedBy);
    }

    [Fact]
    public async Task Recorded_on_the_application_when_added_and_withdrawn()
    {
        await Client.Add("k1", "o1", Dana).ShouldBe(HttpStatusCode.Created);
        var added = await Client.Application("k1", "Customer Support Agent");
        Assert.Equal("Dana", added.ChangedBy);

        await Client.Withdraw(added.Id, "draft", Omar).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal("Omar", (await Client.Application("k1", "Customer Support Agent")).ChangedBy);
    }

    [Theory]
    [InlineData("k2")]
    [InlineData("k4")]
    [InlineData("k5")]
    [InlineData("k6")]
    public async Task Sample_applications(string candidateId)
    {
        var profile = await Client.Profile(candidateId);

        Assert.NotEmpty(profile.Applications);
        Assert.All(profile.Applications, a => Assert.Null(a.ChangedBy));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("r9")]
    public async Task Unknown_recruiter(string? recruiter)
    {
        var id = await Client.ApplicationId("k6", "Customer Support Agent");
        var before = await SavedData.Rows();
        Func<Task<HttpResponseMessage>>[] changes =
        [
            () => Client.Add("k1", "o1", recruiter),
            () => Client.Present(id, recruiter),
            () => Client.Withdraw(id, "draft", recruiter)
        ];

        foreach (var change in changes)
        {
            await change().ShouldBeRefused(HttpStatusCode.BadRequest, "UNKNOWN_RECRUITER",
                "No valid recruiter was sent.", "Choose a recruiter in the menu.");
        }

        Assert.Equal(before, await SavedData.Rows());
    }

    private static async Task ShouldBeWarned(Task<HttpResponseMessage> save, string currentSummary)
    {
        var body = await save.ShouldBeRefused(HttpStatusCode.Conflict, "SUMMARY_CHANGED",
            "Another recruiter changed this summary.", "Read the new summary, then save again if needed.");

        Assert.Equal(currentSummary, body.GetProperty("currentSummary").GetString());
    }
}
