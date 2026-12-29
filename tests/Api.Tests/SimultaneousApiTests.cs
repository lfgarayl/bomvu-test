using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Api.Data;
using Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using static Api.Tests.ApiCalls;

namespace Api.Tests;

// "Rules hold for simultaneous actions", "Two saves at the same moment" and "Reset during a change"
[Collection("api")]
public class SimultaneousApiTests(ApiFixture fixture) : ApiTest(fixture)
{
    private const int Rounds = 20;
    private const string LuciaSummary = "Six years in phone and chat support.";
    private const string PeterSummary = "Worked in both sales and support.";
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public Task Case_8_present_to_two_clients_at_once() => Repeat(async () =>
    {
        var support = await Client.ApplicationId("k6", "Customer Support Agent");
        var sales = await Client.ApplicationId("k6", "Sales Representative");

        var (dana, omar) = await Together(() => Client.Present(support, Dana), () => Client.Present(sales, Omar));

        AssertOneOf(
            $"Dana: {await Answer(dana)}\nOmar: {await Answer(omar)}\nSaved: {await Saved("k6")}",
            "Dana: 204\n"
                + "Omar: 409 RESERVED_FOR_OTHER_CLIENT | Peter Vale is reserved for Example Dental."
                + " | Withdraw the presented application for Customer Support Agent first.\n"
                + "Saved: o1 Presented r1, o3 Draft -",
            "Dana: 409 RESERVED_FOR_OTHER_CLIENT | Peter Vale is reserved for Example Roofing."
                + " | Withdraw the presented application for Sales Representative first.\n"
                + "Omar: 204\n"
                + "Saved: o1 Draft -, o3 Presented r2");
    });

    [Fact]
    public Task Same_add_twice_at_once() => Repeat(async () =>
    {
        var (dana, omar) = await Together(() => Client.Add("k1", "o1", Dana), () => Client.Add("k1", "o1", Omar));

        const string refused = "409 ALREADY_ACTIVE | Lucia Ferro already has a draft for Customer Support Agent."
            + " | Use the existing application in this profile.";
        AssertOneOf(
            $"Dana: {await Answer(dana)}\nOmar: {await Answer(omar)}\nSaved: {await Saved("k1")}",
            $"Dana: 201\nOmar: {refused}\nSaved: o1 Draft r1",
            $"Dana: {refused}\nOmar: 201\nSaved: o1 Draft r2");
    });

    [Fact]
    public Task Add_and_present_to_different_clients_at_once() => Repeat(async () =>
    {
        await Client.Add("k1", "o1").ShouldBe(HttpStatusCode.Created);
        var draft = await Client.ApplicationId("k1", "Customer Support Agent");

        var (present, add) = await Together(() => Client.Present(draft, Dana), () => Client.Add("k1", "o3", Omar));

        AssertOneOf(
            $"Present: {await Answer(present)}\nAdd: {await Answer(add)}\nSaved: {await Saved("k1")}",
            // The add went first
            "Present: 204\nAdd: 201\nSaved: o1 Presented r1, o3 Draft r2",
            // The present went first
            "Present: 204\n"
                + "Add: 409 RESERVED_FOR_OTHER_CLIENT | Lucia Ferro is reserved for Example Dental."
                + " | Withdraw the presented application for Customer Support Agent first.\n"
                + "Saved: o1 Presented r1");
    });

    [Fact]
    public Task Two_saves_at_the_same_moment() => Repeat(async () =>
    {
        const string danas = "Dana's summary.";
        const string omars = "Omar's summary.";

        var (dana, omar) = await Together(
            () => Client.SaveSummary("k1", danas, LuciaSummary),
            () => Client.SaveSummary("k1", omars, LuciaSummary));

        const string refused = "409 SUMMARY_CHANGED | Another recruiter changed this summary."
            + " | Read the new summary, then save again if needed. | currentSummary: ";
        AssertOneOf(
            $"Dana: {await Answer(dana)}\nOmar: {await Answer(omar)}\nStored: {await SavedData.Summary("k1")}",
            $"Dana: 204\nOmar: {refused}{danas}\nStored: {danas}",
            $"Dana: {refused}{omars}\nOmar: 204\nStored: {omars}");
    });

    [Fact]
    public Task Reset_during_a_change() => Repeat(async () =>
    {
        var (reset, add) = await Together(() => Client.Reset(), () => Client.Add("k1", "o1"));

        var answers = $"Reset: {await Answer(reset)}, add: {await Answer(add)}";
        Assert.True(reset.StatusCode == HttpStatusCode.NoContent && (int)add.StatusCode < 500, answers);

        // With or without the added draft: take it away, and the rest must be the sample data
        await using (var db = ApiFixture.Database())
        {
            var removed = await db.Applications.Where(a => a.CandidateId == "k1" && a.OpeningId == "o1").ExecuteDeleteAsync();
            Assert.True(removed == 0 || add.StatusCode == HttpStatusCode.Created, $"{answers}, but a draft was saved");
        }
        await SavedData.ShouldEqualSampleData();
    });

    [Fact]
    public Task Reset_during_a_change_that_is_another_reset() => Repeat(async () =>
    {
        var (first, second) = await Together(() => Client.Reset(), () => Client.Reset());

        AssertOneOf($"{await Answer(first)}, {await Answer(second)}", "204, 204");
        await SavedData.ShouldEqualSampleData();
    });

    [Fact]
    public async Task Different_candidates_do_not_wait()
    {
        await using var db = ApiFixture.Database();
        await using var held = await LockCandidate(db, "k6");

        var response = await Client.Add("k1", "o1").WaitAsync(Timeout);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // The test plays the other recruiter: it locks Peter Vale, lets the request arrive, and only then
    // saves its change. The request must decide on that change, so it has to lock before it reads.
    [Theory]
    [InlineData("add", "RESERVED_FOR_OTHER_CLIENT")]
    [InlineData("present", "RESERVED_FOR_OTHER_CLIENT")]
    [InlineData("withdraw", "STATUS_CHANGED")]
    [InlineData("save summary", "SUMMARY_CHANGED")]
    public async Task Rules_hold_for_simultaneous_actions_each_decision_uses_the_previous_result(
        string action, string expectedCode)
    {
        await WarmUp();
        var support = await Client.ApplicationId("k6", "Customer Support Agent");
        var sales = await Client.ApplicationId("k6", "Sales Representative");
        Func<Task<HttpResponseMessage>> send = action switch
        {
            "add" => () => Client.Add("k6", "o4"),
            "present" => () => Client.Present(sales),
            "withdraw" => () => Client.Withdraw(support, "draft"),
            "save summary" => () => Client.SaveSummary("k6", "A new summary.", PeterSummary),
            _ => throw new ArgumentOutOfRangeException(nameof(action))
        };

        Task<HttpResponseMessage> request;
        await using (var db = ApiFixture.Database())
        await using (var held = await LockCandidate(db, "k6"))
        {
            request = Task.Run(send);
            await Task.Delay(500);

            await db.Applications.Where(a => a.Id == Guid.Parse(support))
                .ExecuteUpdateAsync(set => set.SetProperty(a => a.Status, ApplicationStatus.Presented));
            await db.Candidates.Where(c => c.Id == "k6")
                .ExecuteUpdateAsync(set => set.SetProperty(c => c.Summary, "Changed first."));
            await held.CommitAsync();
        }

        Assert.StartsWith($"409 {expectedCode} ", await Answer(await request.WaitAsync(Timeout)));
    }

    [Fact]
    public async Task Rules_hold_for_simultaneous_actions_present_sees_a_summary_cleared_first()
    {
        await WarmUp();
        var draft = await Client.ApplicationId("k6", "Customer Support Agent");

        Task<HttpResponseMessage> request;
        await using (var db = ApiFixture.Database())
        await using (var held = await LockCandidate(db, "k6"))
        {
            request = Task.Run(() => Client.Present(draft));
            await Task.Delay(500);

            await db.Candidates.Where(c => c.Id == "k6")
                .ExecuteUpdateAsync(set => set.SetProperty(c => c.Summary, ""));
            await held.CommitAsync();
        }

        Assert.StartsWith("409 SUMMARY_REQUIRED ", await Answer(await request.WaitAsync(Timeout)));
    }

    // Runs the round from the sample data again and again, and reports every round that failed
    private async Task Repeat(Func<Task> round)
    {
        await WarmUp();

        var failed = new List<string>();
        for (var number = 1; number <= Rounds; number++)
        {
            await Client.Reset().ShouldBe(HttpStatusCode.NoContent);
            var error = await Record.ExceptionAsync(() => round().WaitAsync(Timeout));
            if (error is not null) failed.Add($"--- round {number}\n{error.Message}");
        }

        Assert.True(failed.Count == 0,
            $"{failed.Count} of {Rounds} rounds failed: {string.Join(", ", failed.Select(f => f.Split('\n')[0][10..]))}."
            + $" The first of them:\n{string.Join('\n', failed.Take(3))}");
    }

    // Uses every write once, so that a slow first call can't hide a race or look like waiting
    private async Task WarmUp()
    {
        var draft = await Client.ApplicationId("k6", "Customer Support Agent");
        await Client.Add("k1", "o1").ShouldBe(HttpStatusCode.Created);
        await Client.Present(draft).ShouldBe(HttpStatusCode.NoContent);
        await Client.Withdraw(draft, "presented").ShouldBe(HttpStatusCode.NoContent);
        await Client.SaveSummary("k1", "Warm up.", LuciaSummary).ShouldBe(HttpStatusCode.NoContent);
        await Client.Reset().ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task<(HttpResponseMessage, HttpResponseMessage)> Together(
        Func<Task<HttpResponseMessage>> first, Func<Task<HttpResponseMessage>> second)
    {
        var responses = await Task.WhenAll(Task.Run(first), Task.Run(second)).WaitAsync(Timeout);
        return (responses[0], responses[1]);
    }

    // The status, followed for a refusal by everything it says
    private static async Task<string> Answer(HttpResponseMessage response)
    {
        var status = ((int)response.StatusCode).ToString();
        if (response.Content.Headers.ContentType?.MediaType != "application/problem+json") return status;

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (!body.TryGetProperty("code", out var code)) return status;

        var answer = $"{status} {code} | {body.GetProperty("reason")} | {body.GetProperty("fix")}";
        return body.TryGetProperty("currentSummary", out var current) ? $"{answer} | currentSummary: {current}" : answer;
    }

    // The candidate's saved applications: opening, status and who changed it
    private static async Task<string> Saved(string candidateId)
    {
        await using var db = ApiFixture.Database();
        var applications = await db.Applications
            .Where(a => a.CandidateId == candidateId)
            .OrderBy(a => a.OpeningId)
            .ToListAsync();
        return string.Join(", ", applications.Select(a => $"{a.OpeningId} {a.Status} {a.ChangedBy ?? "-"}"));
    }

    private static void AssertOneOf(string actual, params string[] allowed) =>
        Assert.True(allowed.Contains(actual),
            $"Got:\n{actual}\nExpected:\n{string.Join("\nor:\n", allowed)}");

    // Held until the transaction is committed or disposed
    private static async Task<IDbContextTransaction> LockCandidate(
        AppDbContext db, string candidateId)
    {
        var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM candidates WHERE id = {candidateId} FOR UPDATE");
        return transaction;
    }
}
