using AiWebsiteBuilder.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AiWebsiteBuilder.Api.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<GeneratedSite> GeneratedSites => Set<GeneratedSite>();
    public DbSet<GeneratedFile> GeneratedFiles => Set<GeneratedFile>();
    public DbSet<UploadedImage> UploadedImages => Set<UploadedImage>();
    public DbSet<GenerationLog> GenerationLogs => Set<GenerationLog>();
    public DbSet<GeneratedSiteVersion> GeneratedSiteVersions => Set<GeneratedSiteVersion>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GeneratedSite>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.Slug).IsUnique();
            entity.Property(x => x.Prompt).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.Slug).HasMaxLength(140).IsRequired();
            entity.Property(x => x.Title).HasMaxLength(180).IsRequired();
            entity.Property(x => x.Status).HasMaxLength(40).IsRequired();
            entity.Property(x => x.PublicUrl).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.ArchitectureSummary).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.ErrorMessage).HasMaxLength(4000);
        });

        modelBuilder.Entity<GeneratedFile>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.FileName).HasMaxLength(120).IsRequired();
            entity.Property(x => x.FileType).HasMaxLength(40).IsRequired();
            entity.Property(x => x.FilePath).HasMaxLength(1200).IsRequired();
            entity.HasOne(x => x.GeneratedSite)
                .WithMany(x => x.Files)
                .HasForeignKey(x => x.GeneratedSiteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UploadedImage>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => x.TempRequestId);
            entity.Property(x => x.TempRequestId).HasMaxLength(80);
            entity.Property(x => x.OriginalFileName).HasMaxLength(260).IsRequired();
            entity.Property(x => x.BlobFileName).HasMaxLength(300).IsRequired();
            entity.Property(x => x.BlobPath).HasMaxLength(1000).IsRequired();
            entity.Property(x => x.PublicUrl).HasMaxLength(1200).IsRequired();
            entity.Property(x => x.ContentType).HasMaxLength(120).IsRequired();
            entity.HasOne(x => x.GeneratedSite)
                .WithMany(x => x.Images)
                .HasForeignKey(x => x.GeneratedSiteId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<GenerationLog>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Message).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Level).HasMaxLength(40).IsRequired();
            entity.HasOne(x => x.GeneratedSite)
                .WithMany(x => x.Logs)
                .HasForeignKey(x => x.GeneratedSiteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GeneratedSiteVersion>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Prompt).HasMaxLength(4000).IsRequired();
            entity.Property(x => x.UpdateInstruction).HasMaxLength(4000);
            entity.Property(x => x.FilesSnapshotPath).HasMaxLength(1200).IsRequired();
            entity.HasIndex(x => new { x.GeneratedSiteId, x.VersionNumber }).IsUnique();
            entity.HasOne(x => x.GeneratedSite)
                .WithMany(x => x.Versions)
                .HasForeignKey(x => x.GeneratedSiteId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
