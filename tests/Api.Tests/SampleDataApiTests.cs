using System.Net;
using Api.Domain;

namespace Api.Tests;

// specs/sample-data, except "Reset during a change"
[Collection("api")]
public class SampleDataResetApiTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Reset_after_changes()
    {
        await Client.Add("k1", "o1").ShouldBe(HttpStatusCode.Created);
        await Client.Present(await Client.ApplicationId("k6", "Customer Support Agent")).ShouldBe(HttpStatusCode.NoContent);
        await Client.Withdraw(await Client.ApplicationId("k2", "Customer Support Agent"), "presented")
            .ShouldBe(HttpStatusCode.NoContent);
        await Client.SaveSummary("k3", "Three years in support.", "").ShouldBe(HttpStatusCode.NoContent);

        await Client.Reset().ShouldBe(HttpStatusCode.NoContent);

        await SavedData.ShouldEqualSampleData();
    }
}

// These start from an empty database and their own app, not from a reset
[Collection("api")]
public class SampleDataStartApiTests
{
    [Fact]
    public async Task First_start()
    {
        await ApiFixture.DeleteDatabase();

        await using var app = ApiFixture.CreateApp();
        app.CreateClient();

        await SavedData.ShouldEqualSampleData();
    }

    [Fact]
    public async Task Restart()
    {
        await ApiFixture.DeleteDatabase();
        await using (var first = ApiFixture.CreateApp())
        {
            await first.CreateClient().Add("k1", "o1").ShouldBe(HttpStatusCode.Created);
        }

        await using var second = ApiFixture.CreateApp();
        var draft = await second.CreateClient().Application("k1", "Customer Support Agent");

        Assert.Equal("draft", draft.Status);
        Assert.Equal(ApplicationStatus.Draft, Assert.Single(await SavedData.Applications("k1", "o1")).Status);
    }
}
