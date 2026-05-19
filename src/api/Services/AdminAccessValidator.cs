using AiWebsiteBuilder.Api.Configuration;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;

namespace AiWebsiteBuilder.Api.Services;

public sealed class AdminAccessValidator(IOptions<AdminAccessOptions> options) : IAdminAccessValidator
{
    private readonly AdminAccessOptions _options = options.Value;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_options.ApiKey) || !string.IsNullOrWhiteSpace(_options.Password);

    public bool IsValid(HttpRequest request)
    {
        if (!IsConfigured)
        {
            return request.HttpContext.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();
        }

        var suppliedApiKey = request.Headers["X-Admin-Api-Key"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(_options.ApiKey) && FixedEquals(_options.ApiKey, suppliedApiKey))
        {
            return true;
        }

        var suppliedPassword = request.Headers["X-Admin-Password"].FirstOrDefault();
        return !string.IsNullOrWhiteSpace(_options.Password) && FixedEquals(_options.Password, suppliedPassword);
    }

    private static bool FixedEquals(string expected, string? actual)
    {
        if (string.IsNullOrWhiteSpace(actual))
        {
            return false;
        }

        var expectedBytes = Encoding.UTF8.GetBytes(expected);
        var actualBytes = Encoding.UTF8.GetBytes(actual);
        return expectedBytes.Length == actualBytes.Length && CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }
}
