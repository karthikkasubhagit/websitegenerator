namespace AiWebsiteBuilder.Api.Models;

public sealed class UploadedImage
{
    public Guid Id { get; set; }
    public Guid? GeneratedSiteId { get; set; }
    public string? TempRequestId { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string BlobFileName { get; set; } = string.Empty;
    public string BlobPath { get; set; } = string.Empty;
    public string PublicUrl { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsOrphaned { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public GeneratedSite? GeneratedSite { get; set; }
}
