namespace Api.Domain;

// Why an action is refused, and what to do about it
public record Block(string Code, string Reason, string Fix);

// An application with the opening it is for and that opening's client
public record ApplicationDetails(Application Application, Opening Opening, Client Client);

// "applications" are the candidate's applications; withdrawn ones never count.
// Every function returns null when the action is allowed.
// The order of the checks is the order in docs/api-contract.md.
public static class ApplicationRules
{
    public static Block? CanAdd(
        Candidate candidate, Opening opening, Client client,
        IReadOnlyCollection<ApplicationDetails> applications)
    {
        if (opening.Status == OpeningStatus.Closed) return Closed(opening);

        var active = applications.FirstOrDefault(a =>
            a.Opening.Id == opening.Id && a.Application.Status != ApplicationStatus.Withdrawn);
        if (active is not null) return AlreadyActive(candidate, opening, active.Application.Status);

        return Reserved(candidate, client, applications);
    }

    public static Block? CanPresent(
        Candidate candidate, ApplicationDetails application,
        IReadOnlyCollection<ApplicationDetails> applications)
    {
        var status = application.Application.Status;
        if (status != ApplicationStatus.Draft) return NotADraft(status);

        if (application.Opening.Status == OpeningStatus.Closed) return Closed(application.Opening);

        var reserved = Reserved(candidate, application.Client, applications);
        if (reserved is not null) return reserved;

        if (string.IsNullOrWhiteSpace(candidate.Summary))
            return new Block("SUMMARY_REQUIRED", $"{candidate.Name} has no summary.", "Write a summary before presenting.");

        return null;
    }

    // expectedStatus is the status the recruiter saw on the screen
    public static Block? CanWithdraw(Application application, ApplicationStatus expectedStatus)
    {
        if (application.Status == ApplicationStatus.Withdrawn)
            return new Block("ALREADY_WITHDRAWN", "This application is already withdrawn.", "Add the candidate again if needed.");

        if (application.Status != expectedStatus)
            return new Block("STATUS_CHANGED", $"This application is now {Text(application.Status)}.", "Check it and try again.");

        return null;
    }

    private static Block AlreadyActive(Candidate candidate, Opening opening, ApplicationStatus status)
    {
        var reason = status == ApplicationStatus.Draft
            ? $"{candidate.Name} already has a draft for {opening.Title}."
            : $"{candidate.Name} is already presented for {opening.Title}.";
        return new Block("ALREADY_ACTIVE", reason, "Use the existing application in this profile.");
    }

    // A presented application reserves the candidate for its client, even if its opening is now closed
    private static Block? Reserved(
        Candidate candidate, Client client, IReadOnlyCollection<ApplicationDetails> applications)
    {
        var elsewhere = applications
            .Where(a => a.Application.Status == ApplicationStatus.Presented && a.Client.Id != client.Id)
            .OrderBy(a => a.Opening.Title)
            .ToList();
        if (elsewhere.Count == 0) return null;

        var titles = elsewhere.Select(a => a.Opening.Title).ToList();
        var fix = titles.Count == 1
            ? $"Withdraw the presented application for {titles[0]} first."
            : $"Withdraw the presented applications for {string.Join(", ", titles.SkipLast(1))} and {titles[^1]} first.";

        return new Block("RESERVED_FOR_OTHER_CLIENT", $"{candidate.Name} is reserved for {elsewhere[0].Client.Name}.", fix);
    }

    private static Block Closed(Opening opening) =>
        new("OPENING_CLOSED", $"{opening.Title} is closed.", "Choose an open opening.");

    private static Block NotADraft(ApplicationStatus status) =>
        new("NOT_A_DRAFT", $"This application is already {Text(status)}.",
            status == ApplicationStatus.Presented ? "Nothing to do." : "Add the candidate to the opening again.");

    private static string Text(ApplicationStatus status) => status.ToString().ToLowerInvariant();
}
