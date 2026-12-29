using System.Text.Json;

namespace Api.Features;

// Bodies are read by hand: automatic binding answers a bad body with an empty 400,
// and does so before the recruiter has been checked
public static class RequestBody
{
    // A body that is not JSON comes back empty, so its fields count as missing
    public static async Task<JsonElement> Read(HttpRequest request)
    {
        if (!request.HasJsonContentType()) return default;
        try
        {
            return await request.ReadFromJsonAsync<JsonElement>();
        }
        catch (JsonException)
        {
            return default;
        }
    }

    // Null when the field is missing or is not a string
    public static string? Text(this JsonElement body, string field) =>
        body.ValueKind == JsonValueKind.Object
        && body.TryGetProperty(field, out var value)
        && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
}
