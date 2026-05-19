namespace AiWebsiteBuilder.Api.Models;

public sealed class GeneratedSiteVersion
{
    public Guid Id { get; set; }
    public Guid GeneratedSiteId { get; set; }
    public int VersionNumber { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public string? UpdateInstruction { get; set; }
    public string FilesSnapshotPath { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public GeneratedSite? GeneratedSite { get; set; }
}
