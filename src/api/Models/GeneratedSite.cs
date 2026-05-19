namespace AiWebsiteBuilder.Api.Models;

public sealed class GeneratedSite
{
    public Guid Id { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = GeneratedSiteStatuses.Pending;
    public string PublicUrl { get; set; } = string.Empty;
    public string ArchitectureSummary { get; set; } = string.Empty;
    public string? ErrorMessage { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<GeneratedFile> Files { get; set; } = [];
    public ICollection<UploadedImage> Images { get; set; } = [];
    public ICollection<GenerationLog> Logs { get; set; } = [];
    public ICollection<GeneratedSiteVersion> Versions { get; set; } = [];
}

public static class GeneratedSiteStatuses
{
    public const string Pending = "Pending";
    public const string Generating = "Generating";
    public const string Ready = "Ready";
    public const string Failed = "Failed";
    public const string Archived = "Archived";
}
