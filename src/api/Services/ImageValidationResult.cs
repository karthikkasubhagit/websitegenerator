namespace AiWebsiteBuilder.Api.Services;

public sealed record ImageValidationResult(bool IsValid, string? Error, string? NormalizedContentType);
