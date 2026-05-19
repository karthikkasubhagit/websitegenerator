# Azure Linux VM Deployment

These steps assume Ubuntu on an Azure Linux VM and a public Azure Blob Storage container created separately.

## 1. Install Dependencies

```bash
sudo apt-get update
sudo apt-get install -y nginx postgresql postgresql-contrib ca-certificates curl
```

Install .NET 8 runtime:

```bash
wget https://packages.microsoft.com/config/ubuntu/24.04/packages-microsoft-prod.deb -O packages-microsoft-prod.deb
sudo dpkg -i packages-microsoft-prod.deb
sudo apt-get update
sudo apt-get install -y aspnetcore-runtime-8.0
```

Install Node.js LTS:

```bash
curl -fsSL https://deb.nodesource.com/setup_lts.x | sudo -E bash -
sudo apt-get install -y nodejs
```

## 2. Prepare PostgreSQL

```bash
sudo -u postgres psql
```

```sql
CREATE DATABASE ai_website_builder;
CREATE USER ai_builder WITH ENCRYPTED PASSWORD '<strong-password>';
GRANT ALL PRIVILEGES ON DATABASE ai_website_builder TO ai_builder;
\q
```

## 3. Create Static Site Folder

```bash
sudo mkdir -p /var/www/generated-sites
sudo chown -R www-data:www-data /var/www/generated-sites
sudo chmod -R 750 /var/www/generated-sites
```

If the .NET API runs under a dedicated user, add that user to `www-data` or change ownership so the API can write generated files and Nginx can read them.

## 4. Configure Environment Variables

Create `/etc/ai-website-builder/api.env`:

```bash
sudo mkdir -p /etc/ai-website-builder
sudo nano /etc/ai-website-builder/api.env
```

```ini
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://127.0.0.1:5002
ConnectionStrings__DefaultConnection=Host=localhost;Port=5432;Database=ai_website_builder;Username=ai_builder;Password=<strong-password>
AzureBlobStorage__ConnectionString=<azure-storage-connection-string>
AzureBlobStorage__ContainerName=<container-name>
AzureBlobStorage__PublicBaseUrl=https://<account>.blob.core.windows.net/<container-name>
AdminAccess__ApiKey=<long-random-admin-key>
GeneratedSites__RootPath=/var/www/generated-sites
GeneratedSites__PublicBaseUrl=http://<vm-ip-or-domain>/sites
NG_ALLOWED_HOSTS=<vm-ip-or-domain>
```

```bash
sudo chown root:www-data /etc/ai-website-builder/api.env
sudo chmod 640 /etc/ai-website-builder/api.env
```

## 5. Build Angular SSR App

From the repository:

```bash
cd src/frontend
npm ci
npm run build
```

Copy the build output to the VM app directory:

```bash
sudo mkdir -p /opt/ai-website-builder/frontend
sudo rsync -a dist/frontend/ /opt/ai-website-builder/frontend/
```

Run the Angular SSR server with your process manager of choice. A simple option is a separate systemd service using:

```bash
PORT=4000 NG_ALLOWED_HOSTS=<vm-ip-or-domain> node /opt/ai-website-builder/frontend/server/server.mjs
```

Bind it to a local port such as `127.0.0.1:4000`.

## 6. Publish .NET API

From the repository:

```bash
dotnet publish src/api/AiWebsiteBuilder.Api.csproj -c Release -o publish/api
sudo mkdir -p /opt/ai-website-builder/api
sudo rsync -a publish/api/ /opt/ai-website-builder/api/
sudo chown -R www-data:www-data /opt/ai-website-builder/api
```

Apply migrations:

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update --project src/api/AiWebsiteBuilder.Api.csproj --startup-project src/api/AiWebsiteBuilder.Api.csproj
```

For production migration execution, run the command from the VM with the same connection string that the service will use.

## 7. Install systemd Service

Copy `docs/systemd-sample.service`:

```bash
sudo cp docs/systemd-sample.service /etc/systemd/system/ai-website-builder-api.service
sudo systemctl daemon-reload
sudo systemctl enable --now ai-website-builder-api
sudo systemctl status ai-website-builder-api
```

## 8. Configure Nginx

Copy `docs/nginx-sample.conf` to `/etc/nginx/sites-available/ai-website-builder` and update `server_name`.

```bash
sudo cp docs/nginx-sample.conf /etc/nginx/sites-available/ai-website-builder
sudo ln -s /etc/nginx/sites-available/ai-website-builder /etc/nginx/sites-enabled/ai-website-builder
sudo nginx -t
sudo systemctl reload nginx
```

Nginx responsibilities:

- Serve generated websites from `/sites/`
- Reverse proxy `/api/` to the .NET API
- Reverse proxy the Angular SSR app to the Node SSR process

## 9. Smoke Test

```bash
curl http://127.0.0.1:5002/api/generated-sites
curl http://<vm-ip-or-domain>/sites/
```

Open the Angular app, enter the admin key, upload supported images, generate a site, then open the returned `/sites/{slug}/` URL.
