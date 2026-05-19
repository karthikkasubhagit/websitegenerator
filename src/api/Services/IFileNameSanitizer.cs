namespace AiWebsiteBuilder.Api.Services;

public interface IFileNameSanitizer
{
    string SanitizeFileName(string fileName);
    string SanitizeSlug(string value);
}
