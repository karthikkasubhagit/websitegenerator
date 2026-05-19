namespace AiWebsiteBuilder.Api.Services;

public interface IWebsiteGeneratorService
{
    Task<GeneratedWebsiteOutput> GenerateAsync(WebsiteGenerationRequest request, CancellationToken cancellationToken);
}
