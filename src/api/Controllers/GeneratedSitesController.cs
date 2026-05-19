using AiWebsiteBuilder.Api.Configuration;
using AiWebsiteBuilder.Api.Data;
using AiWebsiteBuilder.Api.Dtos;
using AiWebsiteBuilder.Api.Models;
using AiWebsiteBuilder.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiWebsiteBuilder.Api.Controllers;

[ApiController]
[Route("api/generated-sites")]
public sealed class GeneratedSitesController(
    AppDbContext db,
    IImageUploadService imageUploadService,
    IWebsiteGeneratorService generator,
    IStaticSiteFileService fileService,
    ICostControlService costControlService,
    ISlugService slugService,
    IOptions<GeneratedSitesOptions> generatedSitesOptions) : ControllerBase
{
    private readonly GeneratedSitesOptions _generatedSitesOptions = generatedSitesOptions.Value;

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGeneratedSiteRequest request, CancellationToken cancellationToken)
    {
        var uploadedImageIds = request.UploadedImageIds?.Distinct().ToArray() ?? [];

        try
        {
            await costControlService.EnsureCanGenerateAsync(request.Prompt, uploadedImageIds.Length, cancellationToken);
            var images = await imageUploadService.GetActiveImagesAsync(uploadedImageIds, cancellationToken);

            var site = new GeneratedSite
            {
                Id = Guid.NewGuid(),
                Prompt = request.Prompt.Trim(),
                Title = slugService.CreateTitle(request.Prompt),
                Status = GeneratedSiteStatuses.Generating,
                ArchitectureSummary = string.Empty,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            site.Slug = slugService.CreateSlug(site.Title, site.Id);
            site.PublicUrl = $"{_generatedSitesOptions.PublicBaseUrl.TrimEnd('/')}/{site.Slug}/";

            db.GeneratedSites.Add(site);
            db.GenerationLogs.Add(CreateLog(site.Id, "Generation attempt", "Information"));
            await db.SaveChangesAsync(cancellationToken);

            var result = await GenerateAndWriteAsync(site, request.Prompt, null, images, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GeneratedSiteDto>>> GetAll(CancellationToken cancellationToken)
    {
        var sites = await db.GeneratedSites
            .AsNoTracking()
            .Where(x => !x.IsDeleted)
            .OrderByDescending(x => x.UpdatedAt)
            .Include(x => x.Images.Where(image => image.IsActive))
            .Include(x => x.Files)
            .Include(x => x.Versions)
            .ToListAsync(cancellationToken);

        return Ok(sites.Select(ToDto).ToArray());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GeneratedSiteDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var site = await db.GeneratedSites
            .AsNoTracking()
            .Include(x => x.Images.Where(image => image.IsActive))
            .Include(x => x.Files)
            .Include(x => x.Versions)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        return site is null ? NotFound() : Ok(ToDto(site));
    }

    [HttpPut("{id:guid}/regenerate")]
    public async Task<IActionResult> Regenerate(Guid id, [FromBody] RegenerateGeneratedSiteRequest request, CancellationToken cancellationToken)
    {
        var additionalIds = request.AdditionalUploadedImageIds?.Distinct().ToArray() ?? [];

        try
        {
            var site = await db.GeneratedSites
                .Include(x => x.Images)
                .Include(x => x.Files)
                .Include(x => x.Versions)
                .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

            if (site is null)
            {
                return NotFound();
            }

            var additionalImages = await imageUploadService.GetActiveImagesAsync(additionalIds, cancellationToken);
            var existingImages = request.KeepExistingImages
                ? site.Images.Where(x => x.IsActive).ToArray()
                : [];
            var selectedImages = existingImages.Concat(additionalImages).DistinctBy(x => x.Id).ToArray();

            await costControlService.EnsureCanRegenerateAsync(site.Id, request.UpdateInstruction, selectedImages.Length, cancellationToken);

            var versionNumber = site.Versions.Count == 0 ? 1 : site.Versions.Max(x => x.VersionNumber) + 1;
            var backupPath = await fileService.BackupActiveFilesAsync(site, versionNumber, cancellationToken);
            db.GeneratedSiteVersions.Add(new GeneratedSiteVersion
            {
                Id = Guid.NewGuid(),
                GeneratedSiteId = site.Id,
                VersionNumber = versionNumber,
                Prompt = site.Prompt,
                UpdateInstruction = request.UpdateInstruction,
                FilesSnapshotPath = backupPath,
                CreatedAt = DateTimeOffset.UtcNow
            });

            foreach (var image in site.Images)
            {
                image.GeneratedSiteId = null;
                image.IsOrphaned = true;
            }

            foreach (var image in selectedImages)
            {
                image.GeneratedSiteId = site.Id;
                image.IsOrphaned = false;
                image.IsActive = true;
            }

            site.Status = GeneratedSiteStatuses.Generating;
            site.ErrorMessage = null;
            site.UpdatedAt = DateTimeOffset.UtcNow;
            db.GenerationLogs.Add(CreateLog(site.Id, "Regeneration attempt", "Information"));

            var result = await GenerateAndWriteAsync(site, site.Prompt, request.UpdateInstruction, selectedImages, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var site = await db.GeneratedSites
            .Include(x => x.Images)
            .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted, cancellationToken);

        if (site is null)
        {
            return NotFound();
        }

        var archivedPath = await fileService.ArchiveAsync(site, cancellationToken);
        site.IsDeleted = true;
        site.DeletedAt = DateTimeOffset.UtcNow;
        site.Status = GeneratedSiteStatuses.Archived;
        site.UpdatedAt = DateTimeOffset.UtcNow;

        foreach (var image in site.Images)
        {
            image.IsActive = false;
            image.IsOrphaned = true;
        }

        db.GenerationLogs.Add(CreateLog(site.Id, archivedPath is null ? "Archived metadata" : $"Archived files to {archivedPath}", "Information"));
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<GeneratedSiteDto> GenerateAndWriteAsync(
        GeneratedSite site,
        string prompt,
        string? updateInstruction,
        IReadOnlyList<UploadedImage> images,
        CancellationToken cancellationToken)
    {
        try
        {
            var output = await generator.GenerateAsync(new WebsiteGenerationRequest(
                site.Id,
                prompt,
                updateInstruction,
                site.Slug,
                site.PublicUrl,
                images.Select(x => new WebsiteImage(x.PublicUrl, x.OriginalFileName, CreateAltText(x.OriginalFileName))).ToArray()), cancellationToken);

            var files = await fileService.WriteActiveFilesAsync(site, output.Files, cancellationToken);
            foreach (var image in images)
            {
                image.GeneratedSiteId = site.Id;
                image.IsOrphaned = false;
            }

            site.Title = output.Title;
            site.Status = GeneratedSiteStatuses.Ready;
            site.ArchitectureSummary = output.ArchitectureSummary;
            site.ErrorMessage = null;
            site.UpdatedAt = DateTimeOffset.UtcNow;

            db.GeneratedFiles.RemoveRange(site.Files);
            db.GeneratedFiles.AddRange(files);
            db.GenerationLogs.Add(CreateLog(site.Id, "Generation success", "Information"));
            await db.SaveChangesAsync(cancellationToken);

            db.Entry(site).Collection(x => x.Images).IsLoaded = false;
            db.Entry(site).Collection(x => x.Files).IsLoaded = false;
            db.Entry(site).Collection(x => x.Versions).IsLoaded = false;
            await db.Entry(site).Collection(x => x.Images).LoadAsync(cancellationToken);
            await db.Entry(site).Collection(x => x.Files).LoadAsync(cancellationToken);
            await db.Entry(site).Collection(x => x.Versions).LoadAsync(cancellationToken);
            return ToDto(site);
        }
        catch (Exception ex)
        {
            site.Status = GeneratedSiteStatuses.Failed;
            site.ErrorMessage = ex.Message;
            site.UpdatedAt = DateTimeOffset.UtcNow;
            db.GenerationLogs.Add(CreateLog(site.Id, "Generation failure", "Error"));
            await db.SaveChangesAsync(cancellationToken);
            throw;
        }
    }

    private static GenerationLog CreateLog(Guid siteId, string message, string level)
    {
        return new GenerationLog
        {
            Id = Guid.NewGuid(),
            GeneratedSiteId = siteId,
            Message = message,
            Level = level,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }

    private static string CreateAltText(string fileName)
    {
        var text = Path.GetFileNameWithoutExtension(fileName)
            .Replace('-', ' ')
            .Replace('_', ' ')
            .Trim();
        return string.IsNullOrWhiteSpace(text) ? "Uploaded website image" : $"Uploaded image: {text}";
    }

    private static GeneratedSiteDto ToDto(GeneratedSite site)
    {
        return new GeneratedSiteDto(
            site.Id,
            site.Prompt,
            site.Slug,
            site.Title,
            site.Status,
            site.PublicUrl,
            site.ArchitectureSummary,
            site.ErrorMessage,
            site.IsDeleted,
            site.DeletedAt,
            site.CreatedAt,
            site.UpdatedAt,
            site.Images.Where(x => x.IsActive).OrderBy(x => x.CreatedAt).Select(ToImageDto).ToArray(),
            site.Files.OrderBy(x => x.FileName).Select(ToFileDto).ToArray(),
            site.Versions.OrderByDescending(x => x.VersionNumber).Select(ToVersionDto).ToArray());
    }

    private static UploadedImageDto ToImageDto(UploadedImage image)
    {
        return new UploadedImageDto(image.Id, image.OriginalFileName, image.ContentType, image.SizeBytes, image.PublicUrl);
    }

    private static GeneratedFileDto ToFileDto(GeneratedFile file)
    {
        return new GeneratedFileDto(file.Id, file.FileName, file.FileType, file.FilePath, file.CreatedAt);
    }

    private static GeneratedSiteVersionDto ToVersionDto(GeneratedSiteVersion version)
    {
        return new GeneratedSiteVersionDto(version.Id, version.VersionNumber, version.UpdateInstruction, version.FilesSnapshotPath, version.CreatedAt);
    }
}
