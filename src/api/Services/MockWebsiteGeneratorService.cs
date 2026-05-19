using System.Net;
using System.Text;

namespace AiWebsiteBuilder.Api.Services;

public sealed class MockWebsiteGeneratorService : IWebsiteGeneratorService
{
    private static readonly string[] AllowedFiles = ["index.html", "styles.css", "script.js", "architecture.md"];

    public Task<GeneratedWebsiteOutput> GenerateAsync(WebsiteGenerationRequest request, CancellationToken cancellationToken)
    {
        // TODO: Replace this deterministic mock with a real AI generation adapter after Phase 1 guardrails are finalized.
        var title = CreateTitle(request.Prompt);
        var description = CreateDescription(request.Prompt, request.UpdateInstruction);
        var architectureSummary = CreateArchitectureSummary(request.PublicUrl);
        var images = request.Images;

        var files = new Dictionary<string, string>
        {
            ["index.html"] = CreateHtml(title, description, request, images),
            ["styles.css"] = CreateCss(images.Count > 0),
            ["script.js"] = CreateScript(),
            ["architecture.md"] = architectureSummary
        };

        if (files.Keys.Any(file => !AllowedFiles.Contains(file, StringComparer.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The generator attempted to write an unsupported file.");
        }

        return Task.FromResult(new GeneratedWebsiteOutput(title, architectureSummary, files));
    }

    private static string CreateHtml(string title, string description, WebsiteGenerationRequest request, IReadOnlyList<WebsiteImage> images)
    {
        var escapedTitle = Html(title);
        var escapedDescription = Html(description);
        var heroImage = images.FirstOrDefault();
        var gallery = images.Skip(1).ToArray();
        var heroMedia = heroImage is null
            ? """
              <div class="hero-placeholder" role="img" aria-label="Abstract generated website preview"></div>
              """
            : $"""
              <img class="hero-image" src="{Attr(heroImage.PublicUrl)}" alt="{Attr(heroImage.AltText)}" loading="eager">
              """;

        var galleryHtml = gallery.Length == 0
            ? """
              <article class="feature-card">
                <span>01</span>
                <h3>Responsive sections</h3>
                <p>Clean static HTML and CSS tuned for desktop and mobile visitors.</p>
              </article>
              <article class="feature-card">
                <span>02</span>
                <h3>Fast static hosting</h3>
                <p>No backend runtime is needed by this generated website.</p>
              </article>
              <article class="feature-card">
                <span>03</span>
                <h3>Accessible markup</h3>
                <p>Semantic structure, descriptive image text, and simple navigation.</p>
              </article>
              """
            : string.Join(Environment.NewLine, gallery.Select((image, index) => $"""
              <article class="image-card">
                <img src="{Attr(image.PublicUrl)}" alt="{Attr(image.AltText)}" loading="lazy">
                <div>
                  <span>{index + 1:00}</span>
                  <h3>{Html(Path.GetFileNameWithoutExtension(image.OriginalFileName))}</h3>
                </div>
              </article>
              """));

        var updateNote = string.IsNullOrWhiteSpace(request.UpdateInstruction)
            ? string.Empty
            : $"""
              <section class="section">
                <p class="eyebrow">Latest update</p>
                <h2>Regenerated with new direction</h2>
                <p>{Html(request.UpdateInstruction)}</p>
              </section>
              """;

        return $$"""
          <!doctype html>
          <html lang="en">
          <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{{escapedTitle}}</title>
            <meta name="description" content="{{escapedDescription}}">
            <meta property="og:title" content="{{escapedTitle}}">
            <meta property="og:description" content="{{escapedDescription}}">
            <meta property="og:type" content="website">
            <meta property="og:url" content="{{Attr(request.PublicUrl)}}">
            <link rel="stylesheet" href="styles.css">
          </head>
          <body>
            <header class="site-header">
              <a class="brand" href="#top">{{escapedTitle}}</a>
              <nav aria-label="Primary">
                <a href="#overview">Overview</a>
                <a href="#showcase">Showcase</a>
                <a href="#contact">Contact</a>
              </nav>
            </header>

            <main id="top">
              <section class="hero">
                <div class="hero-copy">
                  <p class="eyebrow">Static website</p>
                  <h1>{{escapedTitle}}</h1>
                  <p>{{escapedDescription}}</p>
                  <a class="button" href="#contact">Start the conversation</a>
                </div>
                <div class="hero-media">
                  {{heroMedia}}
                </div>
              </section>

              <section id="overview" class="section split">
                <div>
                  <p class="eyebrow">Overview</p>
                  <h2>Built from your prompt</h2>
                </div>
                <p>{{Html(request.Prompt)}}</p>
              </section>

              {{updateNote}}

              <section id="showcase" class="section">
                <p class="eyebrow">Showcase</p>
                <h2>Visual system</h2>
                <div class="card-grid">
                  {{galleryHtml}}
                </div>
              </section>

              <section id="contact" class="section callout">
                <p class="eyebrow">Ready</p>
                <h2>Simple, static, and quick to host</h2>
                <p>This Phase 1 website is only HTML, CSS, JavaScript, and externally hosted image URLs.</p>
              </section>
            </main>

            <footer>
              <span>Generated by AI Website Builder</span>
            </footer>
            <script src="script.js"></script>
          </body>
          </html>
          """;
    }

    private static string CreateCss(bool hasImages)
    {
        var mediaBackground = hasImages
            ? "background: #f6f7f9;"
            : "background: linear-gradient(135deg, #14532d 0%, #0f766e 45%, #f59e0b 100%);";

        return $$"""
          :root {
            color-scheme: light;
            --ink: #172018;
            --muted: #607066;
            --paper: #fffdf7;
            --line: #d9ded4;
            --accent: #0f766e;
            --accent-strong: #14532d;
            --warm: #f59e0b;
          }

          * {
            box-sizing: border-box;
          }

          body {
            margin: 0;
            font-family: Inter, ui-sans-serif, system-ui, -apple-system, BlinkMacSystemFont, "Segoe UI", sans-serif;
            color: var(--ink);
            background: var(--paper);
          }

          a {
            color: inherit;
          }

          .site-header {
            position: sticky;
            top: 0;
            z-index: 10;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 1rem;
            padding: 1rem clamp(1rem, 4vw, 4rem);
            border-bottom: 1px solid rgba(23, 32, 24, 0.1);
            background: rgba(255, 253, 247, 0.92);
            backdrop-filter: blur(16px);
          }

          .brand {
            font-weight: 800;
            text-decoration: none;
          }

          nav {
            display: flex;
            gap: 1rem;
            color: var(--muted);
            font-size: 0.95rem;
          }

          nav a,
          .button {
            text-decoration: none;
          }

          .hero {
            display: grid;
            grid-template-columns: minmax(0, 1fr) minmax(280px, 0.85fr);
            gap: clamp(2rem, 6vw, 6rem);
            align-items: center;
            min-height: 78vh;
            padding: clamp(3rem, 7vw, 7rem) clamp(1rem, 4vw, 4rem);
          }

          .hero-copy {
            max-width: 760px;
          }

          .eyebrow {
            margin: 0 0 0.75rem;
            color: var(--accent);
            font-size: 0.78rem;
            font-weight: 800;
            text-transform: uppercase;
          }

          h1,
          h2,
          h3,
          p {
            overflow-wrap: anywhere;
          }

          h1 {
            margin: 0;
            max-width: 12ch;
            font-size: clamp(3rem, 8vw, 7.5rem);
            line-height: 0.95;
          }

          h2 {
            margin: 0;
            font-size: clamp(2rem, 4vw, 4rem);
            line-height: 1;
          }

          h3 {
            margin: 0.35rem 0 0;
            font-size: 1.1rem;
          }

          p {
            color: var(--muted);
            font-size: 1.04rem;
            line-height: 1.7;
          }

          .hero-copy > p:not(.eyebrow) {
            max-width: 62ch;
            margin: 1.5rem 0 2rem;
            font-size: 1.15rem;
          }

          .button {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-height: 48px;
            padding: 0 1.2rem;
            border-radius: 6px;
            color: white;
            background: var(--accent-strong);
            font-weight: 800;
          }

          .hero-media {
            min-height: 360px;
            border: 1px solid var(--line);
            overflow: hidden;
            {{mediaBackground}}
          }

          .hero-image,
          .image-card img {
            display: block;
            width: 100%;
            height: 100%;
            object-fit: cover;
          }

          .hero-placeholder {
            width: 100%;
            height: 100%;
            min-height: 360px;
            background:
              linear-gradient(90deg, rgba(255,255,255,0.78) 1px, transparent 1px) 0 0 / 46px 46px,
              linear-gradient(0deg, rgba(255,255,255,0.78) 1px, transparent 1px) 0 0 / 46px 46px;
          }

          .section {
            padding: clamp(3rem, 7vw, 7rem) clamp(1rem, 4vw, 4rem);
            border-top: 1px solid var(--line);
          }

          .split {
            display: grid;
            grid-template-columns: minmax(0, 0.8fr) minmax(0, 1.2fr);
            gap: clamp(1.5rem, 5vw, 5rem);
          }

          .card-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 1rem;
            margin-top: 2rem;
          }

          .feature-card,
          .image-card {
            min-height: 260px;
            border: 1px solid var(--line);
            background: #ffffff;
          }

          .feature-card {
            padding: 1.25rem;
          }

          .feature-card span,
          .image-card span {
            color: var(--warm);
            font-weight: 900;
          }

          .image-card {
            display: grid;
            grid-template-rows: 220px auto;
          }

          .image-card div {
            padding: 1rem;
          }

          .callout {
            background: #f2f7f3;
          }

          footer {
            padding: 2rem clamp(1rem, 4vw, 4rem);
            color: var(--muted);
            border-top: 1px solid var(--line);
          }

          @media (max-width: 780px) {
            .site-header,
            nav {
              align-items: flex-start;
              flex-direction: column;
            }

            .hero,
            .split,
            .card-grid {
              grid-template-columns: 1fr;
            }

            h1 {
              max-width: 100%;
              font-size: clamp(2.6rem, 18vw, 4.5rem);
            }

            .hero-media {
              min-height: 280px;
            }
          }
          """;
    }

    private static string CreateScript()
    {
        return """
          document.querySelectorAll('a[href^="#"]').forEach((anchor) => {
            anchor.addEventListener('click', (event) => {
              const target = document.querySelector(anchor.getAttribute('href'));
              if (!target) {
                return;
              }

              event.preventDefault();
              target.scrollIntoView({ behavior: 'smooth', block: 'start' });
            });
          });
          """;
    }

    private static string CreateArchitectureSummary(string publicUrl)
    {
        return $$"""
          # Generated Website Architecture

          - Main app: Angular SSR
          - Backend: .NET 8 API
          - Database: PostgreSQL
          - Image storage: Azure Blob Storage
          - Hosting: Azure Linux VM
          - Web server: Nginx
          - Generated output: Static HTML/CSS/JS files on VM
          - Uploaded images: Azure Blob public URLs
          - URL location of generated site: {{publicUrl}}

          Phase 1 only writes static files: index.html, styles.css, script.js, and architecture.md.
          """;
    }

    private static string CreateTitle(string prompt)
    {
        var words = prompt
            .Split([' ', '\r', '\n', '\t', '.', ',', ';', ':', '!', '?'], StringSplitOptions.RemoveEmptyEntries)
            .Take(7)
            .ToArray();

        return words.Length == 0 ? "Generated Website" : string.Join(' ', words.Select(Capitalize));
    }

    private static string CreateDescription(string prompt, string? updateInstruction)
    {
        var source = string.IsNullOrWhiteSpace(updateInstruction) ? prompt : $"{prompt} {updateInstruction}";
        var normalized = source.ReplaceLineEndings(" ").Trim();
        return normalized.Length <= 155 ? normalized : normalized[..152] + "...";
    }

    private static string Capitalize(string value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? value
            : char.ToUpperInvariant(value[0]) + value[1..].ToLowerInvariant();
    }

    private static string Html(string value)
    {
        return WebUtility.HtmlEncode(value);
    }

    private static string Attr(string value)
    {
        return WebUtility.HtmlEncode(value);
    }
}
