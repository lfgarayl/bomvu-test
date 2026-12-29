using System.Text.Json;
using System.Text.Json.Serialization;
using Api.Data;
using Api.Domain;

namespace Api.Features.SampleData;

// sample-data.json is the data of the test statement, used by the first load and by reset
public static class SampleDataFile
{
    private record Content(
        List<Recruiter> Recruiters,
        List<Client> Clients,
        List<Opening> Openings,
        List<Candidate> Candidates,
        List<Application> Applications);

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // Only adds to the context; the caller saves. Applications get new ids each time.
    public static async Task Add(AppDbContext db)
    {
        await using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "sample-data.json"));
        var content = (await JsonSerializer.DeserializeAsync<Content>(file, Options))!;

        db.AddRange(content.Recruiters);
        db.AddRange(content.Clients);
        db.AddRange(content.Openings);
        db.AddRange(content.Candidates);
        db.AddRange(content.Applications);
    }
}
