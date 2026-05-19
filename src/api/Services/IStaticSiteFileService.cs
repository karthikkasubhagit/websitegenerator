using AiWebsiteBuilder.Api.Models;

namespace AiWebsiteBuilder.Api.Services;

public interface IStaticSiteFileService
{
    string GetSitePath(string slug);
    Task<IReadOnlyList<GeneratedFile>> WriteActiveFilesAsync(GeneratedSite site, IReadOnlyDictionary<string, string> files, CancellationToken cancellationToken);
    Task<string> BackupActiveFilesAsync(GeneratedSite site, int versionNumber, CancellationToken cancellationToken);
    Task<string?> ArchiveAsync(GeneratedSite site, CancellationToken cancellationToken);
}
