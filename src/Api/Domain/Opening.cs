namespace Api.Domain;

public enum OpeningStatus
{
    Open,
    Closed
}

public class Opening
{
    public required string Id { get; set; }
    public required string ClientId { get; set; }
    public required string Title { get; set; }
    public OpeningStatus Status { get; set; }
}
