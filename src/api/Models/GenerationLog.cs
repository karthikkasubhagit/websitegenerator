namespace AiWebsiteBuilder.Api.Models;

public sealed class GenerationLog
{
    public Guid Id { get; set; }
    public Guid GeneratedSiteId { get; set; }
    public string Message { get; set; } = string.Empty;
    public string Level { get; set; } = "Information";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public GeneratedSite? GeneratedSite { get; set; }
}
