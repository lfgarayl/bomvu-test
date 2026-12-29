using Api.Domain;

namespace Api.Features;

// Turns a Block into the ProblemDetails answer, and holds the contract's texts that are not rules
public static class Refusals
{
    public static IResult Refused(
        Block block, int status = StatusCodes.Status409Conflict, string? currentSummary = null)
    {
        var fields = new Dictionary<string, object?>
        {
            ["code"] = block.Code,
            ["reason"] = block.Reason,
            ["fix"] = block.Fix
        };
        if (currentSummary is not null) fields["currentSummary"] = currentSummary;

        return Results.Problem(statusCode: status, extensions: fields);
    }

    public static IResult UnknownRecruiter() => Refused(
        new("UNKNOWN_RECRUITER", "No valid recruiter was sent.", "Choose a recruiter in the menu."),
        StatusCodes.Status400BadRequest);

    public static IResult InvalidRequest(string field) => Refused(
        new("INVALID_REQUEST", $"The request is missing or has an invalid {field}.", "Reload the page and try again."),
        StatusCodes.Status400BadRequest);

    public static IResult SummaryTooLong() => Refused(
        new("SUMMARY_TOO_LONG", "The summary is longer than 2,000 characters.", "Shorten it."),
        StatusCodes.Status400BadRequest);

    public static IResult SummaryChanged(string currentSummary) => Refused(
        new("SUMMARY_CHANGED", "Another recruiter changed this summary.", "Read the new summary, then save again if needed."),
        currentSummary: currentSummary);

    public static IResult CandidateNotFound() => Refused(
        new("CANDIDATE_NOT_FOUND", "This candidate no longer exists.", "Go back to the candidate list."),
        StatusCodes.Status404NotFound);

    public static IResult OpeningNotFound() => Refused(
        new("OPENING_NOT_FOUND", "This opening no longer exists.", "Reload the page."),
        StatusCodes.Status404NotFound);

    public static IResult ApplicationNotFound() => Refused(
        new("APPLICATION_NOT_FOUND", "This application no longer exists.", "Check the current applications."),
        StatusCodes.Status404NotFound);
}
