namespace AiWebsiteBuilder.Api.Configuration;

public sealed class GeneratedSitesOptions
{
    public string RootPath { get; set; } = "/var/www/generated-sites";
    public string PublicBaseUrl { get; set; } = "http://localhost:5002/sites";
}
