# Phase 1 Architecture

## Request Flow

```mermaid
flowchart LR
  User["Admin user"] --> Angular["Angular SSR app"]
  Angular --> API[".NET 8 Web API"]
  API --> Postgres["PostgreSQL metadata"]
  API --> Blob["Azure Blob Storage images"]
  API --> VMFiles["/var/www/generated-sites/{slug}"]
  Nginx["Nginx"] --> Angular
  Nginx --> API
  Nginx --> VMFiles
  SiteVisitor["Site visitor"] --> Nginx
  VMFiles --> BlobUrls["Azure Blob public image URLs"]
```

## Components

- Main app: Angular SSR
- Backend: .NET 8 API
- Database: PostgreSQL
- Image storage: Azure Blob Storage
- Hosting: Azure Linux VM
- Web server: Nginx
- Generated output: Static HTML/CSS/JS files on VM
- Uploaded images: Azure Blob public URLs
- URL location: `/sites/{slug}/`

## Persistence

PostgreSQL stores:

- `GeneratedSites`
- `GeneratedFiles`
- `UploadedImages`
- `GenerationLogs`
- `GeneratedSiteVersions`

Azure Blob Storage stores uploaded images under:

```text
generated-sites/{siteId-or-tempRequestId}/images/{guid}-{safe-file-name}
```

The VM stores generated static files under:

```text
/var/www/generated-sites/{slug}/
```

## Security Boundaries

- Generated websites are static only.
- The backend writes only `index.html`, `styles.css`, `script.js`, and `architecture.md`.
- Uploaded images are validated on the frontend and backend.
- SVG is blocked for Phase 1.
- Filenames and slugs are sanitized.
- Blob storage connection strings stay server-side.
- Mutating API endpoints require admin access.
- Regeneration backs up current files before overwrite.

## Future TODOs

- Replace `MockWebsiteGeneratorService` with a real AI adapter.
- Add authenticated users and per-user ownership.
- Add private blob containers with SAS URLs or Azure CDN.
- Add image compression and WebP conversion.
- Add background jobs for generation and cleanup.
