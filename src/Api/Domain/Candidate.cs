namespace Api.Domain;

public class Candidate
{
    public required string Id { get; set; }
    public required string Name { get; set; }
    public required string Role { get; set; }
    public string Summary { get; set; } = "";
}
