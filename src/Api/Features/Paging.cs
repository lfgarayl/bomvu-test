namespace Api.Features;

public record Page<T>(List<T> Items, int Total);

public static class Paging
{
    public const int Size = 20;

    // False when "page" is not a number
    public static bool TryReadPage(string? page, out int number)
    {
        number = 1;
        if (page is null) return true;
        if (!int.TryParse(page, out var asked)) return false;

        // The upper limit keeps the number of skipped rows from overflowing
        number = Math.Clamp(asked, 1, int.MaxValue / Size);
        return true;
    }
}
