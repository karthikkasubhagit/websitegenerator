using System.Text.RegularExpressions;

namespace AiWebsiteBuilder.Api.Services;

public sealed partial class FileNameSanitizer : IFileNameSanitizer
{
    public string SanitizeFileName(string fileName)
    {
        var safeName = Path.GetFileName(fileName);
        safeName = InvalidFileNameCharactersRegex().Replace(safeName, "-");
        safeName = MultiDashRegex().Replace(safeName, "-").Trim('-', '.', ' ');
        return string.IsNullOrWhiteSpace(safeName) ? "image" : safeName.ToLowerInvariant();
    }

    public string SanitizeSlug(string value)
    {
        var slug = value.Trim().ToLowerInvariant();
        slug = SlugCharactersRegex().Replace(slug, "-");
        slug = MultiDashRegex().Replace(slug, "-").Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? "generated-site" : slug[..Math.Min(slug.Length, 80)];
    }

    [GeneratedRegex("[^a-zA-Z0-9._-]+")]
    private static partial Regex InvalidFileNameCharactersRegex();

    [GeneratedRegex("[^a-z0-9-]+")]
    private static partial Regex SlugCharactersRegex();

    [GeneratedRegex("-+")]
    private static partial Regex MultiDashRegex();
}
