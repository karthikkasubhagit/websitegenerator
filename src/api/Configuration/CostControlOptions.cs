namespace AiWebsiteBuilder.Api.Configuration;

public sealed class CostControlOptions
{
    public int MaxPromptLength { get; set; } = 4000;
    public int MaxImagesPerWebsite { get; set; } = 10;
    public long MaxImageSizeBytes { get; set; } = 5 * 1024 * 1024;
    public long MaxTotalUploadBytes { get; set; } = 50 * 1024 * 1024;
    public int MaxGenerationsPerDay { get; set; } = 25;
    public int MaxRegenerationsPerWebsite { get; set; } = 10;
    public long MaxGeneratedFileBytes { get; set; } = 256 * 1024;
}
