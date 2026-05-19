using AiWebsiteBuilder.Api.Configuration;
using AiWebsiteBuilder.Api.Data;
using AiWebsiteBuilder.Api.Middleware;
using AiWebsiteBuilder.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AzureBlobStorageOptions>(builder.Configuration.GetSection("AzureBlobStorage"));
builder.Services.Configure<GeneratedSitesOptions>(builder.Configuration.GetSection("GeneratedSites"));
builder.Services.Configure<AdminAccessOptions>(builder.Configuration.GetSection("AdminAccess"));
builder.Services.Configure<CostControlOptions>(builder.Configuration.GetSection("CostControl"));
builder.Services.PostConfigure<GeneratedSitesOptions>(options =>
{
    if (!Path.IsPathRooted(options.RootPath))
    {
        options.RootPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, options.RootPath));
    }
});

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString);
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendDev", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:4200",
                "https://localhost:4200",
                "http://127.0.0.1:4200",
                "https://127.0.0.1:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddScoped<IImageUploadService, AzureBlobImageUploadService>();
builder.Services.AddScoped<IWebsiteGeneratorService, MockWebsiteGeneratorService>();
builder.Services.AddScoped<IStaticSiteFileService, StaticSiteFileService>();
builder.Services.AddScoped<ICostControlService, CostControlService>();
builder.Services.AddSingleton<IAdminAccessValidator, AdminAccessValidator>();
builder.Services.AddSingleton<ISlugService, SlugService>();
builder.Services.AddSingleton<IFileNameSanitizer, FileNameSanitizer>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("FrontendDev");
app.UseMiddleware<AdminAccessMiddleware>();

var generatedSitesOptions = app.Services.GetRequiredService<IOptions<GeneratedSitesOptions>>().Value;
Directory.CreateDirectory(generatedSitesOptions.RootPath);
var generatedSitesFileProvider = new PhysicalFileProvider(generatedSitesOptions.RootPath);
app.UseDefaultFiles(new DefaultFilesOptions
{
    FileProvider = generatedSitesFileProvider,
    RequestPath = "/sites",
    DefaultFileNames = ["index.html"]
});
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = generatedSitesFileProvider,
    RequestPath = "/sites",
    ServeUnknownFileTypes = false
});

app.UseAuthorization();
app.MapControllers();

app.Run();
