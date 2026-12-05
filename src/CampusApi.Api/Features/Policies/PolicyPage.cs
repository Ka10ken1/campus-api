using System.Globalization;
using System.Net;
using CampusApi.Api.Features.Policies.Dtos;

namespace CampusApi.Api.Features.Policies;

public static class PolicyPage
{
    public const string ContentSecurityPolicy = "default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'";

    public static string Render(PolicyContentResponse policy)
    {
        var title = WebUtility.HtmlEncode(policy.Title);
        var effective = policy.PublishedAt.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

        return $$"""
            <!doctype html>
            <html lang="en">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{{title}} · Campus</title>
              <style>
                :root {
                  color-scheme: light;
                  --background: #FFFBF5;
                  --surface: #FFFFFF;
                  --text: #1E1B3A;
                  --muted: #6B6785;
                  --accent: #5B4BFF;
                  --border: #EDE8F2;
                }
                * { box-sizing: border-box; }
                html { -webkit-text-size-adjust: 100%; }
                body { margin: 0; padding: 24px 16px 48px; background: var(--background); color: var(--text); font: 16px/1.65 system-ui, -apple-system, "Segoe UI", Roboto, sans-serif; overflow-wrap: break-word; }
                main { max-width: 720px; margin: 0 auto; padding: 32px 24px; background: var(--surface); border: 1px solid var(--border); border-radius: 20px; }
                h1 { margin: 0 0 8px; font-size: 1.9rem; line-height: 1.2; letter-spacing: -0.02em; }
                h2 { margin: 36px 0 10px; padding-top: 24px; border-top: 1px solid var(--border); font-size: 1.25rem; line-height: 1.3; }
                h3 { margin: 20px 0 6px; font-size: 1.05rem; color: var(--accent); }
                p { margin: 0 0 12px; }
                .meta { margin-bottom: 24px; color: var(--muted); font-size: 0.9rem; }
                ul { margin: 0 0 12px; padding-left: 1.25rem; }
                li { margin: 6px 0; }
                li::marker { color: var(--accent); }
                strong { font-weight: 650; }
                @media (max-width: 480px) {
                  body { padding: 0; }
                  main { padding: 24px 20px 48px; border: 0; border-radius: 0; }
                  h1 { font-size: 1.6rem; }
                }
              </style>
            </head>
            <body>
              <main>
                <h1>{{title}}</h1>
                <p class="meta">Version {{policy.Version}} · Effective {{effective}}</p>
                {{policy.Content}}
              </main>
            </body>
            </html>
            """;
    }
}
