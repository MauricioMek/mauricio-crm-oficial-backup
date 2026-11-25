using System.Text;
using Foundation.Access.Abstractions;
using Foundation.Access.Security;
using Foundation.Core.Abstractions;
using Foundation.Core.Utilities;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Infrastructure.Automation;
using M2K.Infrastructure.WhatsApp;
using M2K.Infrastructure.Configuration;
using M2K.Infrastructure.Identity;
using M2K.Infrastructure.Multitenancy;
using M2K.Infrastructure.Persistence;
using M2K.Infrastructure.Persistence.Interceptors;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using M2K.Infrastructure.Authorization;

namespace M2K.Infrastructure;

/// <summary>
/// Composition root for the Infrastructure layer: persistence, multi-tenancy,
/// auditing, identity/auth, health checks and the external automation client.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpContextAccessor();

        // ---- Options ---------------------------------------------------------
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.Configure<N8nOptions>(configuration.GetSection(N8nOptions.SectionName));

        // ---- Cross-cutting services -----------------------------------------
        services.AddSingleton<IClock, SystemClock>();
        var accessOptions = configuration.GetSection("Access").Get<Foundation.Access.Options.AccessModuleOptions>() 
            ?? new Foundation.Access.Options.AccessModuleOptions();
        services.AddSingleton(accessOptions);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<ICurrentUser, CurrentUser>();
        services.AddScoped<ITenantContext, HttpTenantContext>();
        services.AddScoped<ICorrelationIdContext, Correlation.HttpCorrelationIdContext>();
        services.AddScoped<Foundation.Auditing.Abstractions.IAuditStore, Auditing.EfCoreAuditStore>();
        services.AddScoped<IAuditService, Auditing.AuditService>();
        services.AddScoped<ICrmAiService, Ai.CrmAiService>();

        // ---- Storage (Module 9) ---------------------------------------------
        var storageRoot = configuration.GetValue<string>("Storage:LocalStorageRoot")
            ?? Path.Combine(AppContext.BaseDirectory, "uploads");
        Directory.CreateDirectory(storageRoot);
        services.AddSingleton<Foundation.Storage.Abstractions.IObjectStorage>(new Foundation.Storage.Providers.LocalObjectStorage(storageRoot));
        services.AddSingleton(new Foundation.Storage.Validation.FileValidationPolicy(
            MaximumBytes: 50 * 1024 * 1024, // 50MB
            AllowedContentTypes: new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "application/pdf", "image/png", "image/jpeg", "image/gif", "image/webp",
                "text/plain", "text/csv", "application/json", "application/zip",
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                "application/octet-stream"
            }
        ));

        // ---- Persistence ----------------------------------------------------
        services.AddScoped<AuditableEntityInterceptor>();

        services.AddDbContext<ApplicationDbContext>((sp, options) =>
        {
            options.UseNpgsql(
                configuration.GetConnectionString("Default"),
                npgsql => npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));

            options.AddInterceptors(sp.GetRequiredService<AuditableEntityInterceptor>());
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<ApplicationDbContext>());

        // ---- Identity & Token Services --------------------------------------
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ITenantAdminService, TenantAdminService>();
        services.AddScoped<IAdminPasswordSecurityService, AdminPasswordSecurityService>();
        services.AddScoped<IAdminPasswordOtpSender, AdminPasswordOtpSender>();

        // ---- Authentication / Authorization ---------------------------------
        AddJwtAuthentication(services, configuration);
        services.AddAuthorization(options =>
        {
            options.AddPolicy("PlatformAdmin", policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("platform_admin", "true"));
            options.AddPolicy("PlatformAdminOnly", policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim("platform_admin", "true"));
        });
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // ---- External automation (n8n) --------------------------------------
        services.AddHttpClient(nameof(EvolutionWhatsAppConnectionService));
        services.AddHttpClient(nameof(ViaCepDistanceLookup));
        services.AddScoped<IWhatsAppConnectionService, EvolutionWhatsAppConnectionService>();
        services.AddHttpClient(MetaWhatsAppService.ClientName);
        services.AddScoped<M2K.Application.Features.Messaging.IMetaWhatsAppService, MetaWhatsAppService>();
        services.AddSingleton<MetaAiReplyQueue>();
        services.AddSingleton<IMetaAiIngress>(sp => sp.GetRequiredService<MetaAiReplyQueue>());
        services.AddHostedService(sp => sp.GetRequiredService<MetaAiReplyQueue>());
        services.AddHttpClient(AwesomeApiFxRateService.ClientName);
        services.AddScoped<M2K.Application.Features.Messaging.IFxRateService, AwesomeApiFxRateService>();
        services.AddScoped<IDeliveryDistanceLookup, ViaCepDistanceLookup>();
        services.AddScoped<IZipAddressLookup, ViaCepDistanceLookup>();

        services.AddHttpClient<IExternalAutomationClient, N8nAutomationClient>((sp, client) =>
        {
            var baseUrl = configuration.GetSection(N8nOptions.SectionName)["BaseUrl"];
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            }
        });

        // ---- Health checks --------------------------------------------------
        services.AddHealthChecks()
            .AddDbContextCheck<ApplicationDbContext>(name: "database");

        return services;
    }

    private static void AddJwtAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            })
            .AddJwtBearer();

        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((options, jwtOpt) =>
            {
                var jwt = jwtOpt.Value;
                const string defaultDevKey = "m2k_super_secret_signing_key_for_development_purposes_only_12345!";
                var secretKey = string.IsNullOrWhiteSpace(jwt.SecretKey) ? defaultDevKey : jwt.SecretKey;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = !string.IsNullOrWhiteSpace(jwt.Issuer),
                    ValidIssuer = string.IsNullOrWhiteSpace(jwt.Issuer) ? "M2K.Api" : jwt.Issuer,
                    ValidateAudience = !string.IsNullOrWhiteSpace(jwt.Audience),
                    ValidAudience = string.IsNullOrWhiteSpace(jwt.Audience) ? "M2K.Client" : jwt.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
                    ClockSkew = TimeSpan.FromMinutes(1)
                };
            });
    }
}
