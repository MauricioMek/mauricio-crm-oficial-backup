using M2K.Infrastructure.Security;
using Microsoft.AspNetCore.Http;

namespace M2K.UnitTests.Infrastructure;

public class SecurityHeadersMiddlewareTests
{
    [Fact]
    public async Task Invoke_SetsTheBrowserDefenseHeaders()
    {
        var context = new DefaultHttpContext();
        var middleware = new SecurityHeadersMiddleware(_ => Task.CompletedTask);

        await middleware.InvokeAsync(context);
        await context.Response.StartAsync();

        var headers = context.Response.Headers;
        Assert.Equal("nosniff", headers["X-Content-Type-Options"]);
        Assert.Equal("SAMEORIGIN", headers["X-Frame-Options"]);
        Assert.Equal("strict-origin-when-cross-origin", headers["Referrer-Policy"]);
        Assert.Equal(SecurityHeadersMiddleware.PermissionsPolicy, headers["Permissions-Policy"]);
        Assert.Contains("default-src 'self'", headers["Content-Security-Policy"].ToString());
        Assert.Contains("object-src 'none'", headers["Content-Security-Policy"].ToString());
        Assert.Contains("base-uri 'self'", headers["Content-Security-Policy"].ToString());
        Assert.Contains("frame-ancestors 'self'", headers["Content-Security-Policy"].ToString());
        Assert.Contains("https://fonts.gstatic.com", headers["Content-Security-Policy"].ToString());
        Assert.Contains("'unsafe-inline'", headers["Content-Security-Policy"].ToString());
    }
}
