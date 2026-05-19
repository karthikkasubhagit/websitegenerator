# AI Website Builder - Phase 1

Phase 1 is a guarded static website generator. End users enter a prompt and optional images, the backend uploads images to Azure Blob Storage, then writes static `index.html`, `styles.css`, `script.js`, and `architecture.md` files for Nginx to serve.

Phase 1 does not generate backend code for user websites and does not execute generated code on the server.

## Stack

- Frontend: Angular SSR, Angular `21.2.x`
- Backend: .NET 8 Web API
- Database: PostgreSQL with Entity Framework Core migrations
- Image storage: Azure Blob Storage
- Generated static files: Azure Linux VM filesystem
- Web server: Nginx

## Project Structure

```text
/src
  /frontend   Angular SSR app
  /api        .NET 8 Web API
/docs
  deployment.md
  architecture.md
  nginx-sample.conf
  systemd-sample.service
docker-compose.yml
README.md
```

## Local Development

1. Start PostgreSQL and Azurite:

```bash
docker compose up -d
```

2. Apply EF Core migrations:

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/api/AiWebsiteBuilder.Api.csproj --startup-project src/api/AiWebsiteBuilder.Api.csproj
```

3. Run the .NET API:

```bash
dotnet run --project src/api/AiWebsiteBuilder.Api.csproj --launch-profile http
```

4. Run Angular SSR dev server:

```bash
cd src/frontend
npm install
npm start
```

5. Open `http://localhost:4200`.

Local admin key: `local-dev-admin-key`

In local development, the frontend calls the API at `http://localhost:5002/api`. The Angular dev server also has a proxy config for `/sites` so generated website links can be opened during development.

Development writes generated static files under the workspace `generated-sites/` folder. Production defaults to `/var/www/generated-sites/`.

## Configuration

Production values should be environment variables:

```bash
export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=ai_website_builder;Username=ai_builder;Password=<password>"
export AzureBlobStorage__ConnectionString="<storage-connection-string>"
export AzureBlobStorage__ContainerName="<public-container-name>"
export AzureBlobStorage__PublicBaseUrl="https://<account>.blob.core.windows.net/<container>"
export AdminAccess__ApiKey="<long-random-admin-key>"
export GeneratedSites__RootPath="/var/www/generated-sites"
export GeneratedSites__PublicBaseUrl="http://<vm-ip-or-domain>/sites"
export NG_ALLOWED_HOSTS="<vm-ip-or-domain>"
```

Do not expose Azure Storage connection strings or admin secrets to the frontend.

## API

- `POST /api/uploads/images`
- `POST /api/generated-sites`
- `GET /api/generated-sites`
- `GET /api/generated-sites/{id}`
- `PUT /api/generated-sites/{id}/regenerate`
- `DELETE /api/generated-sites/{id}`

Mutating endpoints require `X-Admin-Api-Key` or `X-Admin-Password`.

## Generated Website Rules

- Only these files are written: `index.html`, `styles.css`, `script.js`, `architecture.md`
- Files are written under `/var/www/generated-sites/{slug}/` in production
- Public URL is `http://<vm-ip-or-domain>/sites/{slug}/`
- Blob images are referenced by public Azure Blob URLs
- Uploaded images are not stored permanently on the VM
- Regeneration keeps the same slug and public URL
- Previous active files are backed up to `versions/v{versionNumber}/`

## Azure Linux VM Deployment Summary

1. Install .NET 8 runtime, Node.js LTS, PostgreSQL, and Nginx on the VM.
2. Create the PostgreSQL database and user for `ai_website_builder`.
3. Create `/var/www/generated-sites/`, then set ownership so the .NET API can write files and Nginx can read them.
4. Configure production environment variables:

```bash
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=ai_website_builder;Username=ai_builder;Password=<password>
AzureBlobStorage__ConnectionString=<storage-connection-string>
AzureBlobStorage__ContainerName=<container-name>
AzureBlobStorage__PublicBaseUrl=https://<account>.blob.core.windows.net/<container-name>
AdminAccess__ApiKey=<long-random-admin-key>
GeneratedSites__RootPath=/var/www/generated-sites
GeneratedSites__PublicBaseUrl=http://<vm-ip-or-domain>/sites
NG_ALLOWED_HOSTS=<vm-ip-or-domain>
```

5. Build the Angular SSR app with `npm ci && npm run build`.
6. Publish the API with `dotnet publish src/api/AiWebsiteBuilder.Api.csproj -c Release -o publish/api`.
7. Apply EF Core migrations with `dotnet tool run dotnet-ef database update`.
8. Install the API systemd service from [docs/systemd-sample.service](docs/systemd-sample.service).
9. Configure Nginx using [docs/nginx-sample.conf](docs/nginx-sample.conf), including `/api/` reverse proxy and `/sites/` static serving.
10. Reload systemd and Nginx, then smoke-test generation and the returned `/sites/{slug}/` URL.

Full VM details are in [docs/deployment.md](docs/deployment.md). Architecture details are in [docs/architecture.md](docs/architecture.md).
