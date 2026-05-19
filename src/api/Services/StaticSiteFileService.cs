using AiWebsiteBuilder.Api.Configuration;
using AiWebsiteBuilder.Api.Models;
using Microsoft.Extensions.Options;
using System.Text;

namespace AiWebsiteBuilder.Api.Services;

public sealed class StaticSiteFileService(
    IOptions<GeneratedSitesOptions> generatedSitesOptions,
    IOptions<CostControlOptions> costOptions) : IStaticSiteFileService
{
    private static readonly Dictionary<string, string> AllowedFiles = new(StringComparer.OrdinalIgnoreCase)
    {
        ["index.html"] = "html",
        ["styles.css"] = "css",
        ["script.js"] = "javascript",
        ["architecture.md"] = "markdown"
    };

    private readonly GeneratedSitesOptions _generatedSitesOptions = generatedSitesOptions.Value;
    private readonly CostControlOptions _costOptions = costOptions.Value;

    public string GetSitePath(string slug)
    {
        var root = Path.GetFullPath(_generatedSitesOptions.RootPath);
        var sitePath = Path.GetFullPath(Path.Combine(root, slug));
        if (!sitePath.StartsWith(root, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid site path.");
        }

        return sitePath;
    }

    public async Task<IReadOnlyList<GeneratedFile>> WriteActiveFilesAsync(GeneratedSite site, IReadOnlyDictionary<string, string> files, CancellationToken cancellationToken)
    {
        var unexpectedFile = files.Keys.FirstOrDefault(file => !AllowedFiles.ContainsKey(file));
        if (unexpectedFile is not null)
        {
            throw new InvalidOperationException($"Generated file {unexpectedFile} is not allowed.");
        }

        var missingFile = AllowedFiles.Keys.FirstOrDefault(file => !files.ContainsKey(file));
        if (missingFile is not null)
        {
            throw new InvalidOperationException($"Generated file {missingFile} is missing.");
        }

        var sitePath = GetSitePath(site.Slug);
        Directory.CreateDirectory(sitePath);

        var generatedFiles = new List<GeneratedFile>();
        foreach (var (fileName, content) in files)
        {
            var bytes = Encoding.UTF8.GetBytes(content);
            if (bytes.LongLength > _costOptions.MaxGeneratedFileBytes)
            {
                throw new InvalidOperationException($"{fileName} exceeds the generated file size limit.");
            }

            var filePath = Path.GetFullPath(Path.Combine(sitePath, fileName));
            if (!filePath.StartsWith(sitePath, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Invalid generated file path.");
            }

            await File.WriteAllBytesAsync(filePath, bytes, cancellationToken);
            generatedFiles.Add(new GeneratedFile
            {
                Id = Guid.NewGuid(),
                GeneratedSiteId = site.Id,
                FileName = fileName,
                FileType = AllowedFiles[fileName],
                FilePath = filePath,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        return generatedFiles;
    }

    public async Task<string> BackupActiveFilesAsync(GeneratedSite site, int versionNumber, CancellationToken cancellationToken)
    {
        var sitePath = GetSitePath(site.Slug);
        var versionPath = Path.GetFullPath(Path.Combine(sitePath, "versions", $"v{versionNumber}"));
        if (!versionPath.StartsWith(sitePath, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Invalid version path.");
        }

        Directory.CreateDirectory(versionPath);

        foreach (var fileName in AllowedFiles.Keys)
        {
            var source = Path.Combine(sitePath, fileName);
            if (!File.Exists(source))
            {
                continue;
            }

            var destination = Path.Combine(versionPath, fileName);
            await using var sourceStream = File.OpenRead(source);
            await using var destinationStream = File.Create(destination);
            await sourceStream.CopyToAsync(destinationStream, cancellationToken);
        }

        return versionPath;
    }

    public Task<string?> ArchiveAsync(GeneratedSite site, CancellationToken cancellationToken)
    {
        var sitePath = GetSitePath(site.Slug);
        if (!Directory.Exists(sitePath))
        {
            return Task.FromResult<string?>(null);
        }

        var archiveRoot = Path.Combine(Path.GetFullPath(_generatedSitesOptions.RootPath), "_archived");
        Directory.CreateDirectory(archiveRoot);
        var archivePath = Path.Combine(archiveRoot, $"{site.Slug}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}");
        Directory.Move(sitePath, archivePath);
        return Task.FromResult<string?>(archivePath);
    }
}
