namespace AiWebsiteBuilder.Api.Models;

public sealed class GeneratedFile
{
    public Guid Id { get; set; }
    public Guid GeneratedSiteId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FileType { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public GeneratedSite? GeneratedSite { get; set; }
}
