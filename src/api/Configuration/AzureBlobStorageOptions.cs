namespace AiWebsiteBuilder.Api.Configuration;

public sealed class AzureBlobStorageOptions
{
    public string? ConnectionString { get; set; }
    public string ContainerName { get; set; } = "generated-sites";
    public string? PublicBaseUrl { get; set; }
}
