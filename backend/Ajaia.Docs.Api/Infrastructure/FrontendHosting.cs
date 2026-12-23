namespace Ajaia.Docs.Api.Infrastructure;

/// <summary>
/// Serves the built Angular app from wwwroot, so the whole product is one deployment on one
/// address. In development wwwroot is empty and the Angular dev server is used instead.
/// </summary>
public static class FrontendHosting
{
    private const string ContentSecurityPolicy =
        "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; "
        + "base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static StaticFileOptions StaticFiles => new()
    {
        OnPrepareResponse = context =>
        {
            // Built scripts and styles have a content hash in their name; index.html must stay fresh.
            var isHashed = context.File.Name.EndsWith(".js") || context.File.Name.EndsWith(".css");
            context.Context.Response.Headers.CacheControl =
                isHashed ? "public, max-age=31536000, immutable" : "no-cache";
        },
    };

    public static void UseFrontendFiles(this WebApplication app)
    {
        app.UseDefaultFiles();
        app.UseStaticFiles(StaticFiles);
    }

    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        // Added as the response starts, because error handling clears headers that were set earlier.
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers["Referrer-Policy"] = "same-origin";
            if (!app.Environment.IsDevelopment()) headers.StrictTransportSecurity = "max-age=31536000";
            if (context.Request.Path.StartsWithSegments("/api")) headers.CacheControl = "no-store"; // private data
            // Swagger's page, which only exists in development, needs inline scripts.
            if (!app.Environment.IsDevelopment() || !context.Request.Path.StartsWithSegments("/swagger"))
            {
                headers.ContentSecurityPolicy = ContentSecurityPolicy;
            }
            return Task.CompletedTask;
        });
        return next(context);
    });
}
