using M2K.Application;
using M2K.Infrastructure;
using M2K_n8n_Saas.Middleware;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging (Serilog) ---------------------------------------------------
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

// ---- Composition (Clean Architecture layers) -----------------------------
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

// ---- Web / API -----------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Global error handling as RFC 7807 ProblemDetails.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Brute-force protection for credential endpoints (per client IP).
var loginPermitsPerMinute = builder.Configuration.GetValue("Auth:LoginRateLimitPerMinute", 10);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = loginPermitsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

// Public lead-capture forms are embedded by landing pages on any domain. The form token (not the
// origin) is the tenant selector, no credentials are accepted, so any origin may call them.
builder.Services.AddCors(options => options.AddPolicy("public-forms", policy =>
    policy.AllowAnyOrigin().WithMethods("GET", "POST").WithHeaders("Content-Type")));
var publicFormPermitsPerMinute = builder.Configuration.GetValue("PublicForms:RateLimitPerMinute", 30);
builder.Services.Configure<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>(options =>
    options.AddPolicy("public-forms", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = publicFormPermitsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            })));

// Product picture uploads: authenticated and permission-gated; this caps how fast one client can push files.
var productImageUploadsPerMinute = builder.Configuration.GetValue("ProductImages:UploadsPerMinute", 20);
builder.Services.Configure<Microsoft.AspNetCore.RateLimiting.RateLimiterOptions>(options =>
    options.AddPolicy("product-image-upload", httpContext =>
        System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = productImageUploadsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            })));
builder.Services.AddSingleton<M2K.Application.Common.Interfaces.IProductImageStorage, M2K_n8n_Saas.Storage.LocalProductImageStorage>();

var app = builder.Build();

// ---- Database Migration ----------------------------------------------------
if (!app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<M2K.Infrastructure.Persistence.ApplicationDbContext>();
    if (dbContext.Database.ProviderName != null &&
        dbContext.Database.ProviderName.Contains("Npgsql", StringComparison.OrdinalIgnoreCase))
    {
        await Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions.MigrateAsync(dbContext.Database);

        await M2K.Infrastructure.Identity.SuperAdminSeeder.SeedAsync(
            dbContext,
            scope.ServiceProvider.GetRequiredService<Foundation.Access.Abstractions.IPasswordHasher>(),
            builder.Configuration,
            scope.ServiceProvider.GetRequiredService<ILogger<Program>>());

        await M2K.Infrastructure.Identity.DemoTenantsSeeder.SeedAsync(
            dbContext,
            scope.ServiceProvider.GetRequiredService<Foundation.Access.Abstractions.IPasswordHasher>(),
            scope.ServiceProvider.GetRequiredService<ILogger<Program>>());
    }
}

// ---- HTTP pipeline -------------------------------------------------------
app.UseExceptionHandler();
app.UseMiddleware<M2K.Infrastructure.Security.SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseMiddleware<M2K.Infrastructure.Correlation.CorrelationIdMiddleware>();
app.UseSerilogRequestLogging();

// Dev screens change frequently; never let a cached JS/CSS/HTML file hide the
// current workspace version after the desktop launcher restarts the server.
if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store, no-cache, must-revalidate";
            context.Response.Headers.Pragma = "no-cache";
            return Task.CompletedTask;
        });
        await next();
    });
}

// Serve the landing page (wwwroot/index.html) at "/".
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<M2K.Infrastructure.Multitenancy.TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapFallbackToFile("index.html");

app.Run();

// Exposed so the integration test host (WebApplicationFactory) can reference it.
public partial class Program;
