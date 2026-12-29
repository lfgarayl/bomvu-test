using System.Net;
using Api.Domain;
using static Api.Tests.ApiCalls;

namespace Api.Tests;

// specs/opening-eligibility
[Collection("api")]
public class OpeningApiTests(ApiFixture fixture) : ApiTest(fixture)
{
    [Fact]
    public async Task Can_be_added()
    {
        var openings = await Client.Openings("k1");

        Assert.Equal(
            ["Customer Support Agent", "Office Assistant", "Sales Representative", "Support Engineer"],
            openings.Where(o => o.AddBlock is null).Select(o => o.Title));
    }

    [Fact]
    public async Task Case_2_reserved()
    {
        Assert.Equal(Refusals.TomasReserved(), await Client.AddBlock("k2", "Sales Representative"));
        Assert.Equal(Refusals.TomasReserved(), await Client.AddBlock("k2", "Support Engineer"));
        Assert.Null(await Client.AddBlock("k2", "Office Assistant"));
    }

    [Fact]
    public async Task Several_presented_applications()
    {
        await Client.Add("k2", "o2").ShouldBe(HttpStatusCode.Created);
        await Client.Present(await Client.ApplicationId("k2", "Office Assistant")).ShouldBe(HttpStatusCode.NoContent);

        Assert.Equal(
            Refusals.TomasReserved("Withdraw the presented applications for Customer Support Agent and Office Assistant first."),
            await Client.AddBlock("k2", "Sales Representative"));
    }

    [Fact]
    public async Task Case_5_already_a_draft() =>
        Assert.Equal(Refusals.IvanHasADraft, await Client.AddBlock("k4", "Sales Representative"));

    [Theory]
    [InlineData("k1")]
    [InlineData("k2")]
    [InlineData("k3")]
    [InlineData("k4")]
    [InlineData("k5")]
    [InlineData("k6")]
    public async Task Case_7_closed(string candidateId) =>
        Assert.Equal(Refusals.BookkeeperClosed, await Client.AddBlock(candidateId, "Bookkeeper"));

    [Fact]
    public async Task Several_reasons() =>
        Assert.Equal(Refusals.BookkeeperClosed, await Client.AddBlock("k2", "Bookkeeper"));

    // The server side of "The screen refreshes after every action"

    [Fact]
    public async Task Case_3_freed_on_screen()
    {
        var id = await Client.ApplicationId("k2", "Customer Support Agent");

        await Client.Withdraw(id, "presented").ShouldBe(HttpStatusCode.NoContent);

        Assert.Null(await Client.AddBlock("k2", "Sales Representative"));
    }

    [Fact]
    public async Task Someone_else_acted_first()
    {
        var supportAgent = await Client.ApplicationId("k6", "Customer Support Agent");
        var salesRep = await Client.ApplicationId("k6", "Sales Representative");
        var reserved = new Block(
            "RESERVED_FOR_OTHER_CLIENT",
            "Peter Vale is reserved for Example Dental.",
            "Withdraw the presented application for Customer Support Agent first.");

        await Client.Present(supportAgent, Omar).ShouldBe(HttpStatusCode.NoContent);
        await Client.Present(salesRep, Dana).ShouldBeRefused(reserved);

        var applications = (await Client.Profile("k6")).Applications;
        Assert.Equal(
            [("Customer Support Agent", "presented"), ("Sales Representative", "draft")],
            applications.Select(a => (a.OpeningTitle, a.Status)));
        Assert.Null(applications[0].PresentBlock);
        Assert.Equal(reserved, applications[1].PresentBlock);
    }
}
