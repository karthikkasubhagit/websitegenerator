using AiWebsiteBuilder.Api.Configuration;
using AiWebsiteBuilder.Api.Data;
using AiWebsiteBuilder.Api.Dtos;
using AiWebsiteBuilder.Api.Models;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AiWebsiteBuilder.Api.Services;

public sealed class AzureBlobImageUploadService(
    AppDbContext db,
    IOptions<AzureBlobStorageOptions> blobOptions,
    IOptions<CostControlOptions> costOptions,
    IFileNameSanitizer fileNameSanitizer) : IImageUploadService
{
    private static readonly Dictionary<string, string> ExtensionToContentType = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp",
        [".gif"] = "image/gif"
    };

    private readonly AzureBlobStorageOptions _blobOptions = blobOptions.Value;
    private readonly CostControlOptions _costOptions = costOptions.Value;

    public async Task<UploadImagesResponse> UploadAsync(IFormFileCollection files, string? tempRequestId, CancellationToken cancellationToken)
    {
        if (files.Count == 0)
        {
            throw new InvalidOperationException("At least one image is required.");
        }

        if (files.Count > _costOptions.MaxImagesPerWebsite)
        {
            throw new InvalidOperationException($"A maximum of {_costOptions.MaxImagesPerWebsite} images is allowed.");
        }

        var totalBytes = files.Sum(x => x.Length);
        if (totalBytes > _costOptions.MaxTotalUploadBytes)
        {
            throw new InvalidOperationException($"Total upload size must be less than {_costOptions.MaxTotalUploadBytes} bytes.");
        }

        if (string.IsNullOrWhiteSpace(_blobOptions.ConnectionString)
            || string.IsNullOrWhiteSpace(_blobOptions.ContainerName)
            || string.IsNullOrWhiteSpace(_blobOptions.PublicBaseUrl))
        {
            throw new InvalidOperationException("Azure Blob Storage configuration is incomplete.");
        }

        var requestId = string.IsNullOrWhiteSpace(tempRequestId) ? Guid.NewGuid().ToString("N") : fileNameSanitizer.SanitizeSlug(tempRequestId);
        var container = new BlobContainerClient(_blobOptions.ConnectionString, _blobOptions.ContainerName);
        await container.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);

        var uploaded = new List<UploadedImage>();
        foreach (var file in files)
        {
            var validation = await ValidateAsync(file, cancellationToken);
            if (!validation.IsValid)
            {
                throw new InvalidOperationException(validation.Error);
            }

            var safeFileName = fileNameSanitizer.SanitizeFileName(file.FileName);
            var blobFileName = $"{Guid.NewGuid():N}-{safeFileName}";
            var blobPath = $"generated-sites/{requestId}/images/{blobFileName}";
            var blob = container.GetBlobClient(blobPath);

            await using var stream = file.OpenReadStream();
            await blob.UploadAsync(
                stream,
                new BlobUploadOptions
                {
                    HttpHeaders = new BlobHttpHeaders { ContentType = validation.NormalizedContentType }
                },
                cancellationToken);
            // TODO: Add server-side image compression and WebP renditions after Phase 1.

            var image = new UploadedImage
            {
                Id = Guid.NewGuid(),
                TempRequestId = requestId,
                OriginalFileName = Path.GetFileName(file.FileName),
                BlobFileName = blobFileName,
                BlobPath = blobPath,
                PublicUrl = BuildPublicUrl(blobPath),
                ContentType = validation.NormalizedContentType!,
                SizeBytes = file.Length,
                IsActive = true,
                IsOrphaned = true,
                CreatedAt = DateTimeOffset.UtcNow
            };

            uploaded.Add(image);
            db.UploadedImages.Add(image);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new UploadImagesResponse(requestId, uploaded.Select(ToDto).ToArray());
    }

    public async Task<IReadOnlyList<UploadedImage>> GetActiveImagesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        var uniqueIds = ids.Distinct().ToArray();
        var images = await db.UploadedImages
            .Where(x => uniqueIds.Contains(x.Id) && x.IsActive)
            .ToListAsync(cancellationToken);

        if (images.Count != uniqueIds.Length)
        {
            throw new InvalidOperationException("One or more uploaded images were not found.");
        }

        return images;
    }

    private async Task<ImageValidationResult> ValidateAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length <= 0)
        {
            return new ImageValidationResult(false, $"{file.FileName} is empty.", null);
        }

        if (file.Length > _costOptions.MaxImageSizeBytes)
        {
            return new ImageValidationResult(false, $"{file.FileName} exceeds the 5 MB limit.", null);
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension == ".svg" || file.ContentType.Equals("image/svg+xml", StringComparison.OrdinalIgnoreCase))
        {
            return new ImageValidationResult(false, "SVG uploads are blocked in Phase 1.", null);
        }

        if (!ExtensionToContentType.TryGetValue(extension, out var expectedContentType))
        {
            return new ImageValidationResult(false, $"{file.FileName} uses an unsupported extension.", null);
        }

        if (!file.ContentType.Equals(expectedContentType, StringComparison.OrdinalIgnoreCase)
            && !(extension is ".jpg" or ".jpeg" && file.ContentType.Equals("image/pjpeg", StringComparison.OrdinalIgnoreCase)))
        {
            return new ImageValidationResult(false, $"{file.FileName} has an unsupported MIME type.", null);
        }

        var buffer = new byte[Math.Min(file.Length, 16)];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
        if (!HasValidMagicBytes(extension, buffer.AsSpan(0, read)))
        {
            return new ImageValidationResult(false, $"{file.FileName} does not match its image signature.", null);
        }

        return new ImageValidationResult(true, null, expectedContentType);
    }

    private static bool HasValidMagicBytes(string extension, ReadOnlySpan<byte> bytes)
    {
        return extension switch
        {
            ".jpg" or ".jpeg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
            ".png" => bytes.Length >= 8
                && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
                && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A,
            ".gif" => bytes.Length >= 6
                && bytes[0] == 0x47 && bytes[1] == 0x49 && bytes[2] == 0x46
                && bytes[3] == 0x38 && (bytes[4] == 0x37 || bytes[4] == 0x39) && bytes[5] == 0x61,
            ".webp" => bytes.Length >= 12
                && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50,
            _ => false
        };
    }

    private string BuildPublicUrl(string blobPath)
    {
        var escapedPath = string.Join('/', blobPath.Split('/').Select(Uri.EscapeDataString));
        return $"{_blobOptions.PublicBaseUrl!.TrimEnd('/')}/{escapedPath}";
    }

    private static UploadedImageDto ToDto(UploadedImage image)
    {
        return new UploadedImageDto(image.Id, image.OriginalFileName, image.ContentType, image.SizeBytes, image.PublicUrl);
    }
}
