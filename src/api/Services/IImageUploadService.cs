using AiWebsiteBuilder.Api.Dtos;
using AiWebsiteBuilder.Api.Models;

namespace AiWebsiteBuilder.Api.Services;

public interface IImageUploadService
{
    Task<UploadImagesResponse> UploadAsync(IFormFileCollection files, string? tempRequestId, CancellationToken cancellationToken);
    Task<IReadOnlyList<UploadedImage>> GetActiveImagesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
