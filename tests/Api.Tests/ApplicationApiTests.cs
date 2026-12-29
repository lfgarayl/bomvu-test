using System.Net;
using System.Net.Http.Json;
using Api.Domain;
using static Api.Tests.ApiCalls;

namespace Api.Tests;

// specs/applications, except "Rules hold for simultaneous actions"
[Collection("api")]
public class ApplicationApiTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Reason_and_fix_are_always_present()
    {
        var ivan = await Client.ApplicationId("k4", "Sales Representative");
        var carla = await Client.ApplicationId("k5", "Support Engineer");
        Func<Task<HttpResponseMessage>>[] refusedActions =
        [
            () => Client.Add("k1", "o5"),
            () => Client.Add("k4", "o3"),
            () => Client.Add("k2", "o3"),
            () => Client.Present(carla),
            () => Client.Withdraw(carla, "draft"),
            () => Client.Withdraw(ivan, "presented")
        ];

        foreach (var action in refusedActions)
        {
            var response = await action();

            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var body = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;
            Assert.NotEmpty(body.GetProperty("code").GetString()!);
            Assert.NotEmpty(body.GetProperty("reason").GetString()!);
            Assert.NotEmpty(body.GetProperty("fix").GetString()!);
        }
    }

    [Fact]
    public async Task Application_removed_by_a_reset()
    {
        var oldId = await Client.ApplicationId("k6", "Customer Support Agent");
        await Client.Reset().ShouldBe(HttpStatusCode.NoContent);
        var before = await SavedData.Rows();

        foreach (var request in new[] { () => Client.Present(oldId), () => Client.Withdraw(oldId, "draft") })
        {
            await request().ShouldBeRefused(HttpStatusCode.NotFound, "APPLICATION_NOT_FOUND",
                "This application no longer exists.", "Check the current applications.");
        }

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Case_1_add_to_an_open_opening()
    {
        var response = await Client.Add("k1", "o1");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<Created>();
        var saved = Assert.Single(await SavedData.Applications("k1", "o1"));
        Assert.Equal(ApplicationStatus.Draft, saved.Status);
        Assert.Equal(saved.Id, Guid.Parse(created!.Id));
    }

    [Fact]
    public async Task Case_2_reserved_for_another_client()
    {
        var before = await SavedData.Rows();

        await Client.Add("k2", "o3").ShouldBeRefused(Refusals.TomasReserved());

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Case_2_another_opening_from_the_same_client()
    {
        await Client.Add("k2", "o2").ShouldBe(HttpStatusCode.Created);

        Assert.Equal(ApplicationStatus.Draft, Assert.Single(await SavedData.Applications("k2", "o2")).Status);
    }

    [Fact]
    public async Task Case_4_add_without_a_summary()
    {
        await Client.Add("k3", "o4").ShouldBe(HttpStatusCode.Created);

        Assert.Equal(ApplicationStatus.Draft, Assert.Single(await SavedData.Applications("k3", "o4")).Status);
    }

    [Fact]
    public async Task Case_6_add_again_after_withdrawal()
    {
        var old = Assert.Single(await SavedData.Applications("k5", "o4"));

        await Client.Add("k5", "o4").ShouldBe(HttpStatusCode.Created);

        var saved = await SavedData.Applications("k5", "o4");
        Assert.Equal([ApplicationStatus.Draft, ApplicationStatus.Withdrawn], saved.Select(a => a.Status).Order());
        var unchanged = saved.Single(a => a.Id == old.Id);
        Assert.Equal(ApplicationStatus.Withdrawn, unchanged.Status);
        Assert.Null(unchanged.ChangedBy);
    }

    [Theory]
    [InlineData("k1")]
    [InlineData("k2")]
    [InlineData("k3")]
    [InlineData("k4")]
    [InlineData("k5")]
    [InlineData("k6")]
    public async Task Case_7_closed_opening(string candidateId)
    {
        var before = await SavedData.Rows();

        await Client.Add(candidateId, "o5").ShouldBeRefused(Refusals.BookkeeperClosed);

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Already_active()
    {
        var before = await SavedData.Rows();

        await Client.Add("k4", "o3").ShouldBeRefused(Refusals.IvanHasADraft);

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Already_active_when_presented()
    {
        var before = await SavedData.Rows();

        await Client.Add("k2", "o1").ShouldBeRefused(new Block(
            "ALREADY_ACTIVE",
            "Tomas Quill is already presented for Customer Support Agent.",
            "Use the existing application in this profile."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Drafts_do_not_reserve()
    {
        await Client.Add("k6", "o4").ShouldBe(HttpStatusCode.Created);

        Assert.Equal(ApplicationStatus.Draft, Assert.Single(await SavedData.Applications("k6", "o4")).Status);
    }

    [Fact]
    public async Task Present_a_draft()
    {
        var id = await Client.ApplicationId("k6", "Customer Support Agent");

        await Client.Present(id).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal(ApplicationStatus.Presented, Assert.Single(await SavedData.Applications("k6", "o1")).Status);
    }

    [Fact]
    public async Task Case_4_no_summary()
    {
        await Client.Add("k3", "o4").ShouldBe(HttpStatusCode.Created);
        var id = await Client.ApplicationId("k3", "Support Engineer");
        var before = await SavedData.Rows();

        await Client.Present(id).ShouldBeRefused(Refusals.NalediNeedsSummary);
        Assert.Equal(before, await SavedData.Rows());

        await Client.SaveSummary("k3", "Three years in support.", "").ShouldBe(HttpStatusCode.NoContent);
        await Client.Present(id).ShouldBe(HttpStatusCode.NoContent);
        Assert.Equal(ApplicationStatus.Presented, Assert.Single(await SavedData.Applications("k3", "o4")).Status);
    }

    [Fact]
    public async Task Draft_with_another_client_while_reserved()
    {
        await Client.Present(await Client.ApplicationId("k6", "Customer Support Agent")).ShouldBe(HttpStatusCode.NoContent);
        var draft = await Client.ApplicationId("k6", "Sales Representative");
        var before = await SavedData.Rows();

        await Client.Present(draft).ShouldBeRefused(new Block(
            "RESERVED_FOR_OTHER_CLIENT",
            "Peter Vale is reserved for Example Dental.",
            "Withdraw the presented application for Customer Support Agent first."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Two_openings_from_the_same_client()
    {
        await Client.Add("k2", "o2").ShouldBe(HttpStatusCode.Created);

        await Client.Present(await Client.ApplicationId("k2", "Office Assistant")).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal(ApplicationStatus.Presented, Assert.Single(await SavedData.Applications("k2", "o1")).Status);
        Assert.Equal(ApplicationStatus.Presented, Assert.Single(await SavedData.Applications("k2", "o2")).Status);
    }

    [Fact]
    public async Task Opening_closed_after_the_draft_was_added()
    {
        var id = await Client.ApplicationId("k4", "Sales Representative");
        await using (var db = ApiFixture.Database())
        {
            (await db.Openings.FindAsync("o3"))!.Status = OpeningStatus.Closed;
            await db.SaveChangesAsync();
        }
        var before = await SavedData.Rows();

        await Client.Present(id).ShouldBeRefused(new Block(
            "OPENING_CLOSED", "Sales Representative is closed.", "Choose an open opening."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Not_a_draft()
    {
        var id = await Client.ApplicationId("k2", "Customer Support Agent");
        var before = await SavedData.Rows();

        await Client.Present(id).ShouldBeRefused(new Block(
            "NOT_A_DRAFT", "This application is already presented.", "Nothing to do."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Not_a_draft_when_withdrawn()
    {
        var id = await Client.ApplicationId("k5", "Support Engineer");
        var before = await SavedData.Rows();

        await Client.Present(id).ShouldBeRefused(new Block(
            "NOT_A_DRAFT", "This application is already withdrawn.", "Add the candidate to the opening again."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Case_3_withdrawal_frees_the_candidate()
    {
        var id = await Client.ApplicationId("k2", "Customer Support Agent");

        await Client.Withdraw(id, "presented").ShouldBe(HttpStatusCode.NoContent);
        await Client.Add("k2", "o3").ShouldBe(HttpStatusCode.Created);

        Assert.Equal(ApplicationStatus.Withdrawn, Assert.Single(await SavedData.Applications("k2", "o1")).Status);
        Assert.Equal(ApplicationStatus.Draft, Assert.Single(await SavedData.Applications("k2", "o3")).Status);
    }

    // A05
    [Fact]
    public async Task Withdraw_from_a_closed_opening()
    {
        var id = await Client.ApplicationId("k4", "Sales Representative");
        await using (var db = ApiFixture.Database())
        {
            (await db.Openings.FindAsync("o3"))!.Status = OpeningStatus.Closed;
            await db.SaveChangesAsync();
        }

        await Client.Withdraw(id, "draft").ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Still_reserved_until_every_presented_application_is_withdrawn()
    {
        await Client.Add("k2", "o2").ShouldBe(HttpStatusCode.Created);
        await Client.Present(await Client.ApplicationId("k2", "Office Assistant")).ShouldBe(HttpStatusCode.NoContent);
        await Client.Withdraw(await Client.ApplicationId("k2", "Customer Support Agent"), "presented")
            .ShouldBe(HttpStatusCode.NoContent);
        var before = await SavedData.Rows();

        await Client.Add("k2", "o3").ShouldBeRefused(
            Refusals.TomasReserved("Withdraw the presented application for Office Assistant first."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Already_withdrawn()
    {
        var id = await Client.ApplicationId("k5", "Support Engineer");
        var before = await SavedData.Rows();

        await Client.Withdraw(id, "draft").ShouldBeRefused(new Block(
            "ALREADY_WITHDRAWN", "This application is already withdrawn.", "Add the candidate again if needed."));

        Assert.Equal(before, await SavedData.Rows());
    }

    [Fact]
    public async Task Presented_while_the_screen_showed_a_draft()
    {
        var id = await Client.ApplicationId("k6", "Customer Support Agent");
        await Client.Present(id, Dana).ShouldBe(HttpStatusCode.NoContent);
        var before = await SavedData.Rows();

        await Client.Withdraw(id, "draft", Omar).ShouldBeRefused(new Block(
            "STATUS_CHANGED", "This application is now presented.", "Check it and try again."));

        Assert.Equal(before, await SavedData.Rows());
        Assert.Equal(ApplicationStatus.Presented, Assert.Single(await SavedData.Applications("k6", "o1")).Status);
    }
}
