using Microsoft.AspNetCore.Http;

namespace M2K.Infrastructure.Security;

/// <summary>
/// Browser defense-in-depth: nosniff, same-origin frames, a strict referrer, locked device sensors,
/// and a CSP that still allows the vanilla SPA (inline scripts/styles) and Google Fonts.
/// </summary>
public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public const string ContentSecurityPolicy =
        "default-src 'self'; " +
        "base-uri 'self'; " +
        "object-src 'none'; " +
        "frame-ancestors 'self'; " +
        "script-src 'self' 'unsafe-inline'; " +
        "style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com; " +
        "img-src 'self' data: https:; " +
        "connect-src 'self' https:;";

    public const string PermissionsPolicy = "camera=(), microphone=(), geolocation=()";

    public async Task InvokeAsync(HttpContext context)
    {
        Set(context.Response);
        context.Response.OnStarting(static state =>
        {
            var response = (HttpResponse)state;
            Set(response);
            return Task.CompletedTask;
        }, context.Response);

        await next(context);
    }

    internal static void Set(HttpResponse response)
    {
        var headers = response.Headers;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "SAMEORIGIN";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = PermissionsPolicy;
        headers["Content-Security-Policy"] = ContentSecurityPolicy;
    }
}
