namespace AiWebsiteBuilder.Api.Dtos;

public sealed record UploadedImageDto(
    Guid Id,
    string OriginalFileName,
    string ContentType,
    long SizeBytes,
    string PublicUrl);

public sealed record UploadImagesResponse(
    string TempRequestId,
    IReadOnlyList<UploadedImageDto> Images);

public sealed record CreateGeneratedSiteRequest(
    string Prompt,
    IReadOnlyList<Guid>? UploadedImageIds);

public sealed record RegenerateGeneratedSiteRequest(
    string UpdateInstruction,
    IReadOnlyList<Guid>? AdditionalUploadedImageIds,
    bool KeepExistingImages);

public sealed record GeneratedFileDto(
    Guid Id,
    string FileName,
    string FileType,
    string FilePath,
    DateTimeOffset CreatedAt);

public sealed record GeneratedSiteVersionDto(
    Guid Id,
    int VersionNumber,
    string? UpdateInstruction,
    string FilesSnapshotPath,
    DateTimeOffset CreatedAt);

public sealed record GeneratedSiteDto(
    Guid Id,
    string Prompt,
    string Slug,
    string Title,
    string Status,
    string PublicUrl,
    string ArchitectureSummary,
    string? ErrorMessage,
    bool IsDeleted,
    DateTimeOffset? DeletedAt,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<UploadedImageDto> Images,
    IReadOnlyList<GeneratedFileDto> Files,
    IReadOnlyList<GeneratedSiteVersionDto> Versions);
