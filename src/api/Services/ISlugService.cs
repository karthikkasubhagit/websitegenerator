namespace AiWebsiteBuilder.Api.Services;

public interface ISlugService
{
    string CreateTitle(string prompt);
    string CreateSlug(string title, Guid siteId);
}
