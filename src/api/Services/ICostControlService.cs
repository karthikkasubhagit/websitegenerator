namespace AiWebsiteBuilder.Api.Services;

public interface ICostControlService
{
    Task EnsureCanGenerateAsync(string prompt, int imageCount, CancellationToken cancellationToken);
    Task EnsureCanRegenerateAsync(Guid siteId, string updateInstruction, int imageCount, CancellationToken cancellationToken);
}
