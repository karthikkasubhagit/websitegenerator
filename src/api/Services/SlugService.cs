namespace AiWebsiteBuilder.Api.Services;

public sealed class SlugService(IFileNameSanitizer sanitizer) : ISlugService
{
    public string CreateTitle(string prompt)
    {
        var words = prompt
            .Split([' ', '\r', '\n', '\t', '.', ',', ';', ':', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Take(8)
            .ToArray();

        if (words.Length == 0)
        {
            return "Generated Website";
        }

        var title = string.Join(' ', words);
        return char.ToUpperInvariant(title[0]) + title[1..];
    }

    public string CreateSlug(string title, Guid siteId)
    {
        var baseSlug = sanitizer.SanitizeSlug(title);
        return $"{baseSlug}-{siteId.ToString("N")[..8]}";
    }
}
