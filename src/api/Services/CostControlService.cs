using AiWebsiteBuilder.Api.Configuration;
using AiWebsiteBuilder.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiWebsiteBuilder.Api.Services;

public sealed class CostControlService(
    AppDbContext db,
    IOptions<CostControlOptions> options) : ICostControlService
{
    private readonly CostControlOptions _options = options.Value;

    public async Task EnsureCanGenerateAsync(string prompt, int imageCount, CancellationToken cancellationToken)
    {
        ValidateText(prompt, "Prompt");
        ValidateImageCount(imageCount);

        var startOfUtcDay = new DateTimeOffset(DateTime.UtcNow.Date, TimeSpan.Zero);
        var generationCount = await db.GenerationLogs
            .CountAsync(x => x.CreatedAt >= startOfUtcDay && x.Message == "Generation attempt", cancellationToken);

        if (generationCount >= _options.MaxGenerationsPerDay)
        {
            throw new InvalidOperationException($"Daily generation limit of {_options.MaxGenerationsPerDay} has been reached.");
        }
    }

    public async Task EnsureCanRegenerateAsync(Guid siteId, string updateInstruction, int imageCount, CancellationToken cancellationToken)
    {
        ValidateText(updateInstruction, "Update instruction");
        ValidateImageCount(imageCount);

        var regenerationCount = await db.GeneratedSiteVersions
            .CountAsync(x => x.GeneratedSiteId == siteId, cancellationToken);

        if (regenerationCount >= _options.MaxRegenerationsPerWebsite)
        {
            throw new InvalidOperationException($"Regeneration limit of {_options.MaxRegenerationsPerWebsite} has been reached for this website.");
        }
    }

    private void ValidateText(string text, string label)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new InvalidOperationException($"{label} is required.");
        }

        if (text.Length > _options.MaxPromptLength)
        {
            throw new InvalidOperationException($"{label} must be {_options.MaxPromptLength} characters or fewer.");
        }
    }

    private void ValidateImageCount(int imageCount)
    {
        if (imageCount > _options.MaxImagesPerWebsite)
        {
            throw new InvalidOperationException($"A maximum of {_options.MaxImagesPerWebsite} images is allowed per website.");
        }
    }
}
