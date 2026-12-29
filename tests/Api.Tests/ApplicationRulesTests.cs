using Api.Domain;
using static Api.Domain.ApplicationStatus;

namespace Api.Tests;

// Rules only, no database. Names and ids are those of the sample data.
public class ApplicationRulesTests
{
    private static readonly Client Dental = new() { Id = "c1", Name = "Example Dental" };
    private static readonly Client Roofing = new() { Id = "c2", Name = "Example Roofing" };
    private static readonly Client Software = new() { Id = "c3", Name = "Example Software" };

    private static readonly Opening SupportAgent = NewOpening("o1", Dental, "Customer Support Agent");
    private static readonly Opening OfficeAssistant = NewOpening("o2", Dental, "Office Assistant");
    private static readonly Opening SalesRep = NewOpening("o3", Roofing, "Sales Representative");
    private static readonly Opening SupportEngineer = NewOpening("o4", Software, "Support Engineer");
    private static readonly Opening Bookkeeper = NewOpening("o5", Roofing, "Bookkeeper", OpeningStatus.Closed);

    private static readonly Candidate Tomas = NewCandidate("k2", "Tomas Quill", "Led a support team of eight people.");
    private static readonly Candidate Naledi = NewCandidate("k3", "Naledi Stone", "");

    [Fact]
    public void Add_to_an_open_opening_is_allowed() =>
        Assert.Null(Add(Tomas, SupportAgent, Dental));

    [Fact]
    public void Add_refusal_closed_opening() =>
        Assert.Equal(Closed("Bookkeeper"), Add(Tomas, Bookkeeper, Roofing));

    [Fact]
    public void Add_refusal_already_has_a_draft() =>
        Assert.Equal(
            AlreadyActive("Tomas Quill already has a draft for Sales Representative."),
            Add(Tomas, SalesRep, Roofing, App(Draft, SalesRep, Roofing)));

    [Fact]
    public void Add_refusal_already_presented() =>
        Assert.Equal(
            AlreadyActive("Tomas Quill is already presented for Customer Support Agent."),
            Add(Tomas, SupportAgent, Dental, App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Add_refusal_reserved_for_other_client() =>
        Assert.Equal(
            Reserved("Withdraw the presented application for Customer Support Agent first."),
            Add(Tomas, SalesRep, Roofing, App(Presented, SupportAgent, Dental)));

    // A03
    [Fact]
    public void Add_refusal_reserved_even_if_the_presented_opening_is_now_closed() =>
        Assert.Equal(
            new Block("RESERVED_FOR_OTHER_CLIENT", "Tomas Quill is reserved for Example Roofing.",
                "Withdraw the presented application for Bookkeeper first."),
            Add(Tomas, SupportAgent, Dental, App(Presented, Bookkeeper, Roofing)));

    [Fact]
    public void Add_refusal_several_presented_applications_are_named_by_title() =>
        Assert.Equal(
            Reserved("Withdraw the presented applications for Customer Support Agent and Office Assistant first."),
            Add(Tomas, SalesRep, Roofing,
                App(Presented, OfficeAssistant, Dental),
                App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Add_refusal_three_presented_applications_are_joined_with_commas_and_and()
    {
        var reception = NewOpening("o9", Dental, "Receptionist");

        var block = Add(Tomas, SalesRep, Roofing,
            App(Presented, reception, Dental),
            App(Presented, OfficeAssistant, Dental),
            App(Presented, SupportAgent, Dental));

        Assert.Equal(
            Reserved("Withdraw the presented applications for Customer Support Agent, Office Assistant and Receptionist first."),
            block);
    }

    [Fact]
    public void Add_fix_names_only_presented_applications() =>
        Assert.Equal(
            Reserved("Withdraw the presented application for Customer Support Agent first."),
            Add(Tomas, SalesRep, Roofing,
                App(Presented, SupportAgent, Dental),
                App(Draft, OfficeAssistant, Dental),
                App(Withdrawn, OfficeAssistant, Dental)));

    [Fact]
    public void Add_to_the_same_client_is_allowed() =>
        Assert.Null(Add(Tomas, OfficeAssistant, Dental, App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Add_drafts_do_not_reserve() =>
        Assert.Null(Add(Tomas, SupportEngineer, Software,
            App(Draft, SupportAgent, Dental),
            App(Draft, SalesRep, Roofing)));

    [Fact]
    public void Add_withdrawn_applications_do_not_count() =>
        Assert.Null(Add(Tomas, SupportAgent, Dental,
            App(Withdrawn, SupportAgent, Dental),
            App(Withdrawn, SalesRep, Roofing)));

    [Fact]
    public void Add_without_a_summary_is_allowed() =>
        Assert.Null(Add(Naledi, SupportEngineer, Software));

    [Fact]
    public void Add_order_closed_comes_before_already_active() =>
        Assert.Equal(Closed("Bookkeeper"), Add(Tomas, Bookkeeper, Roofing, App(Draft, Bookkeeper, Roofing)));

    [Fact]
    public void Add_order_closed_comes_before_reserved() =>
        Assert.Equal(Closed("Bookkeeper"), Add(Tomas, Bookkeeper, Roofing, App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Add_order_already_active_comes_before_reserved() =>
        Assert.Equal(
            AlreadyActive("Tomas Quill already has a draft for Sales Representative."),
            Add(Tomas, SalesRep, Roofing,
                App(Draft, SalesRep, Roofing),
                App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Present_a_draft_is_allowed() =>
        Assert.Null(Present(Tomas, App(Draft, SupportAgent, Dental), App(Draft, SalesRep, Roofing)));

    [Fact]
    public void Present_to_the_same_client_is_allowed() =>
        Assert.Null(Present(Tomas, App(Draft, OfficeAssistant, Dental), App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Present_withdrawn_applications_do_not_reserve() =>
        Assert.Null(Present(Tomas, App(Draft, SalesRep, Roofing), App(Withdrawn, SupportAgent, Dental)));

    [Fact]
    public void Present_refusal_already_presented() =>
        Assert.Equal(
            new Block("NOT_A_DRAFT", "This application is already presented.", "Nothing to do."),
            Present(Tomas, App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Present_refusal_already_withdrawn() =>
        Assert.Equal(
            new Block("NOT_A_DRAFT", "This application is already withdrawn.", "Add the candidate to the opening again."),
            Present(Tomas, App(Withdrawn, SupportAgent, Dental)));

    [Fact]
    public void Present_refusal_closed_opening() =>
        Assert.Equal(Closed("Bookkeeper"), Present(Tomas, App(Draft, Bookkeeper, Roofing)));

    [Fact]
    public void Present_refusal_reserved_for_other_client() =>
        Assert.Equal(
            Reserved("Withdraw the presented application for Customer Support Agent first."),
            Present(Tomas, App(Draft, SalesRep, Roofing), App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Present_refusal_several_presented_applications_are_named_by_title() =>
        Assert.Equal(
            Reserved("Withdraw the presented applications for Customer Support Agent and Office Assistant first."),
            Present(Tomas, App(Draft, SalesRep, Roofing),
                App(Presented, OfficeAssistant, Dental),
                App(Presented, SupportAgent, Dental)));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" \r\n\t ")]
    public void Present_refusal_empty_or_whitespace_only_summary(string summary) =>
        Assert.Equal(
            new Block("SUMMARY_REQUIRED", "Naledi Stone has no summary.", "Write a summary before presenting."),
            Present(NewCandidate("k3", "Naledi Stone", summary), App(Draft, SupportEngineer, Software)));

    [Theory]
    [InlineData(Presented)]
    [InlineData(Withdrawn)]
    public void Present_order_not_a_draft_comes_first(ApplicationStatus status)
    {
        // Also closed, reserved and without a summary
        var block = Present(Naledi, App(status, Bookkeeper, Roofing), App(Presented, SupportAgent, Dental));

        Assert.Equal("NOT_A_DRAFT", block?.Code);
    }

    [Fact]
    public void Present_order_closed_comes_before_reserved_and_summary() =>
        Assert.Equal(
            Closed("Bookkeeper"),
            Present(Naledi, App(Draft, Bookkeeper, Roofing), App(Presented, SupportAgent, Dental)));

    [Fact]
    public void Present_order_reserved_comes_before_summary() =>
        Assert.Equal(
            "RESERVED_FOR_OTHER_CLIENT",
            Present(Naledi, App(Draft, SupportEngineer, Software), App(Presented, SupportAgent, Dental))?.Code);

    private static Block Closed(string opening) =>
        new("OPENING_CLOSED", $"{opening} is closed.", "Choose an open opening.");

    private static Block AlreadyActive(string reason) =>
        new("ALREADY_ACTIVE", reason, "Use the existing application in this profile.");

    private static Block Reserved(string fix) =>
        new("RESERVED_FOR_OTHER_CLIENT", "Tomas Quill is reserved for Example Dental.", fix);

    private static Block? Add(Candidate candidate, Opening opening, Client client, params ApplicationDetails[] applications) =>
        ApplicationRules.CanAdd(candidate, opening, client, applications);

    // The application being presented is one of the candidate's applications, as it is in the database
    private static Block? Present(Candidate candidate, ApplicationDetails application, params ApplicationDetails[] others) =>
        ApplicationRules.CanPresent(candidate, application, [application, .. others]);

    private static ApplicationDetails App(ApplicationStatus status, Opening opening, Client client) =>
        new(new Application { Id = Guid.NewGuid(), CandidateId = "k2", OpeningId = opening.Id, Status = status }, opening, client);

    private static Opening NewOpening(string id, Client client, string title, OpeningStatus status = OpeningStatus.Open) =>
        new() { Id = id, ClientId = client.Id, Title = title, Status = status };

    private static Candidate NewCandidate(string id, string name, string summary) =>
        new() { Id = id, Name = name, Role = "Role", Summary = summary };
}
