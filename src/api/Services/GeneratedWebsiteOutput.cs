namespace AiWebsiteBuilder.Api.Services;

public sealed record GeneratedWebsiteOutput(
    string Title,
    string ArchitectureSummary,
    IReadOnlyDictionary<string, string> Files);

public sealed record WebsiteGenerationRequest(
    Guid SiteId,
    string Prompt,
    string? UpdateInstruction,
    string Slug,
    string PublicUrl,
    IReadOnlyList<WebsiteImage> Images);

public sealed record WebsiteImage(
    string PublicUrl,
    string OriginalFileName,
    string AltText);
