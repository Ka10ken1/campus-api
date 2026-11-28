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
                :root { color-scheme: light dark; }
                body { margin: 0; font: 16px/1.6 system-ui, -apple-system, "Segoe UI", Roboto, sans-serif; }
                main { max-width: 720px; margin: 0 auto; padding: 32px 20px 64px; }
                h1 { font-size: 1.9rem; line-height: 1.2; margin: 0 0 4px; }
                h2 { font-size: 1.25rem; margin: 32px 0 8px; }
                h3 { font-size: 1.05rem; margin: 20px 0 4px; }
                .meta { opacity: .7; margin: 0 0 24px; }
                ul { padding-left: 1.25rem; }
                li { margin: 4px 0; }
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
