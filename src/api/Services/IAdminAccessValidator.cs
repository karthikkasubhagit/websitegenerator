namespace AiWebsiteBuilder.Api.Services;

public interface IAdminAccessValidator
{
    bool IsConfigured { get; }
    bool IsValid(HttpRequest request);
}
