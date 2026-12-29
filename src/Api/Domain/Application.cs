namespace Api.Domain;

public enum ApplicationStatus
{
    Draft,
    Presented,
    Withdrawn
}

public class Application
{
    public Guid Id { get; set; }
    public required string CandidateId { get; set; }
    public required string OpeningId { get; set; }
    public ApplicationStatus Status { get; set; }

    // Recruiter who made the last change; null for unchanged sample data
    public string? ChangedBy { get; set; }
}
