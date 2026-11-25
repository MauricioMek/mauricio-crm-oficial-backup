using Foundation.Access.Options;
using Foundation.Access.Security;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using M2K.Infrastructure.Identity;
using M2K.UnitTests.Common.TestBuilders;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace M2K.UnitTests.Identity;

public class TenantAdminAndSeedTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new(new AccessModuleOptions
    {
        PasswordMinLength = 8,
        RequireUppercaseInPassword = true,
        RequireLowercaseInPassword = true,
        RequireDigitInPassword = true,
        PasswordHashIterations = 10_000
    });

    private static IConfiguration Config(string? email, string? password) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["SUPERADMIN_EMAIL"] = email,
            ["SUPERADMIN_PASSWORD"] = password
        }).Build();

    [Fact]
    public async Task SuperAdminSeed_CreatesPlatformAdmin_OnlyOnce_AndSkipsWeakPassword()
    {
        using var db = TestDbContextFactory.Create();

        await SuperAdminSeeder.SeedAsync(db, _hasher, Config("Root@Example.com", "short"), NullLogger.Instance);
        Assert.Empty(db.Accounts);

        var cfg = Config("Root@Example.com", "A-Very-Strong-Pass-123");
        await SuperAdminSeeder.SeedAsync(db, _hasher, cfg, NullLogger.Instance);
        await SuperAdminSeeder.SeedAsync(db, _hasher, cfg, NullLogger.Instance);

        var account = await db.Accounts.SingleAsync();
        Assert.Equal("root@example.com", account.Email);
        Assert.True(account.IsPlatformAdmin);
    }

    [Fact]
    public async Task CreateTenant_ThenUpdateBranding_PersistsColor_AndRejectsInvalidHex()
    {
        using var db = TestDbContextFactory.Create();
        var service = new TenantAdminService(db, _hasher);

        var created = await service.CreateTenantAsync(new CreateTenantRequest(
            "Clínica Mendes", "dona@mendes.com", "Dra. Mendes", "A-Very-Strong-Pass-123"));
        Assert.True(created.IsSuccess);
        Assert.Equal("#10b981", created.Value!.Branding.PrimaryColorHex);

        var updated = await service.UpdateBrandingAsync(created.Value.Id,
            new UpdateTenantBrandingRequest("#3B82F6", null, "https://cdn.example.com/logo.png"));
        Assert.True(updated.IsSuccess);
        Assert.Equal("#3b82f6", updated.Value!.PrimaryColorHex);

        var invalid = await service.UpdateBrandingAsync(created.Value.Id,
            new UpdateTenantBrandingRequest("red;}</style>", null, null));
        Assert.True(invalid.IsFailure);

        var duplicate = await service.CreateTenantAsync(new CreateTenantRequest(
            "Outra", "dona@mendes.com", "Outra Pessoa", "A-Very-Strong-Pass-123"));
        Assert.True(duplicate.IsFailure);
    }

    [Fact]
    public async Task UpdateCatalogAppearance_IsIndependentFromApp_AndCanBeCleared()
    {
        using var db = TestDbContextFactory.Create();
        var service = new TenantAdminService(db, _hasher);
        var created = await service.CreateTenantAsync(new CreateTenantRequest(
            "Clínica Mendes", "dona@mendes.com", "Dra. Mendes", "A-Very-Strong-Pass-123", Plan: PlanTier.Professional));

        var set = await service.UpdateCatalogAppearanceAsync(created.Value!.Id, "#3B82F6", "Light", "(11) 99999-8888");
        Assert.True(set.IsSuccess);
        Assert.Equal("#3b82f6", set.Value!.CatalogPrimaryColorHex);
        Assert.Equal("#10b981", set.Value.PrimaryColorHex);
        Assert.Equal("light", set.Value.CatalogThemeMode);
        Assert.Equal("5511999998888", set.Value.WhatsappNumber);
        Assert.True((await service.UpdateCatalogAppearanceAsync(created.Value.Id, null, null, "123")).IsFailure);
        Assert.Equal("dark", set.Value.ThemeMode);

        Assert.True((await service.UpdateCatalogAppearanceAsync(created.Value.Id, "azul;}", null)).IsFailure);
        Assert.True((await service.UpdateCatalogAppearanceAsync(Guid.NewGuid(), "#3b82f6", null)).IsFailure);

        var cleared = await service.UpdateCatalogAppearanceAsync(created.Value.Id, "", "");
        Assert.True(cleared.IsSuccess);
        Assert.Null(cleared.Value!.CatalogPrimaryColorHex);
        Assert.Null(cleared.Value.CatalogThemeMode);
        Assert.True((await service.UpdateCatalogAppearanceAsync(created.Value.Id, null, "neon")).IsFailure);
    }

    [Fact]
    public async Task UpdateCatalogAppearance_BrandColorIsAProFeature()
    {
        using var db = TestDbContextFactory.Create();
        var service = new TenantAdminService(db, _hasher);
        var start = await service.CreateTenantAsync(new CreateTenantRequest(
            "Padaria Start", "dono@start.com", "Dono", "A-Very-Strong-Pass-123", Plan: PlanTier.Basic));

        var blocked = await service.UpdateCatalogAppearanceAsync(start.Value!.Id, "#ff0000", null, "(11) 99999-8888");
        var sameNothing = await service.UpdateCatalogAppearanceAsync(start.Value.Id, null, null, "(11) 99999-8888");
        await service.UpdatePlanAsync(start.Value.Id, new UpdateTenantPlanRequest(PlanTier.Professional));
        var allowed = await service.UpdateCatalogAppearanceAsync(start.Value.Id, "#ff0000", null, "(11) 99999-8888");

        Assert.True(blocked.IsFailure);
        Assert.Contains("Pro", blocked.Error!.Message);
        Assert.True(sameNothing.IsSuccess); // other fields still save on Start
        Assert.True(allowed.IsSuccess);
    }

    [Fact]
    public async Task GetPlatformMetricsAsync_ReturnsCorrectCountsForTotalActiveAndSuspendedTenants()
    {
        using var db = TestDbContextFactory.Create();
        var service = new TenantAdminService(db, _hasher);

        var tenant1 = await service.CreateTenantAsync(new CreateTenantRequest(
            "Tenant Active 1", "owner1@test.com", "Owner 1", "A-Very-Strong-Pass-123"));
        var tenant2 = await service.CreateTenantAsync(new CreateTenantRequest(
            "Tenant Active 2", "owner2@test.com", "Owner 2", "A-Very-Strong-Pass-123"));
        var tenant3 = await service.CreateTenantAsync(new CreateTenantRequest(
            "Tenant Suspended", "owner3@test.com", "Owner 3", "A-Very-Strong-Pass-123"));

        Assert.True(tenant1.IsSuccess);
        Assert.True(tenant2.IsSuccess);
        Assert.True(tenant3.IsSuccess);

        var suspendedEntity = await db.Tenants.FindAsync(tenant3.Value!.Id);
        Assert.NotNull(suspendedEntity);
        suspendedEntity.IsActive = false;
        await db.SaveChangesAsync();

        var metrics = await service.GetPlatformMetricsAsync();
        Assert.True(metrics.IsSuccess);
        Assert.Equal(3, metrics.Value!.TotalTenants);
        Assert.Equal(2, metrics.Value!.ActiveTenants);
        Assert.Equal(1, metrics.Value!.SuspendedTenants);
    }

    [Fact]
    public async Task UpdateBrandingAndCreateTenant_ValidatesThemeMode()
    {
        using var db = TestDbContextFactory.Create();
        var service = new TenantAdminService(db, _hasher);

        var invalidCreate = await service.CreateTenantAsync(new CreateTenantRequest(
            "Clínica Invalid Theme", "theme1@test.com", "Owner Theme", "A-Very-Strong-Pass-123", ThemeMode: "neon"));
        Assert.True(invalidCreate.IsFailure);

        var created = await service.CreateTenantAsync(new CreateTenantRequest(
            "Clínica Valid Theme", "theme2@test.com", "Owner Theme", "A-Very-Strong-Pass-123", ThemeMode: "light"));
        Assert.True(created.IsSuccess);
        Assert.Equal("light", created.Value!.Branding.ThemeMode);

        var updateLight = await service.UpdateBrandingAsync(created.Value.Id,
            new UpdateTenantBrandingRequest("#10b981", null, null, ThemeMode: "dark"));
        Assert.True(updateLight.IsSuccess);
        Assert.Equal("dark", updateLight.Value!.ThemeMode);

        var updateInvalid = await service.UpdateBrandingAsync(created.Value.Id,
            new UpdateTenantBrandingRequest("#10b981", null, null, ThemeMode: "cyberpunk"));
        Assert.True(updateInvalid.IsFailure);
    }
}
