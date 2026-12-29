namespace Api.Domain;

// Why an action is refused, and what to do about it
public record Block(string Code, string Reason, string Fix);

// An application with the opening it is for and that opening's client
public record ApplicationDetails(Application Application, Opening Opening, Client Client);

// "applications" are the candidate's applications; withdrawn ones never count.
// Both functions return null when the action is allowed.
public static class ApplicationRules
{
    public static Block? CanAdd(
        Candidate candidate, Opening opening, Client client,
        IReadOnlyCollection<ApplicationDetails> applications) =>
        throw new NotImplementedException();

    public static Block? CanPresent(
        Candidate candidate, ApplicationDetails application,
        IReadOnlyCollection<ApplicationDetails> applications) =>
        throw new NotImplementedException();
}
