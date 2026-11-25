using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Foundation.Access.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using AccountStatus = Foundation.Access.Accounts.AccountStatus;
using PlatformAccessRole = Foundation.Access.Accounts.PlatformAccessRole;
using TenantAccessRole = Foundation.Access.Tenancy.TenantAccessRole;

namespace M2K.Infrastructure.Identity;

public sealed partial class TenantAdminService(
    IApplicationDbContext dbContext,
    IPasswordHasher passwordHasher) : ITenantAdminService
{
    public const string DefaultPrimaryColorHex = "#10b981";
    public const string DefaultThemeMode = "dark";
    private const int MinPasswordLength = 12;

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColorRegex();

    public static TenantBrandingDto ToBranding(Tenant tenant) =>
        new(tenant.PrimaryColorHex, tenant.SecondaryColorHex, tenant.LogoUrl, tenant.ThemeMode, tenant.CatalogPrimaryColorHex, tenant.CatalogThemeMode, tenant.WhatsappNumber);

    private static bool IsValidTheme(string? value) => value is "dark" or "light";

    public async Task<OperationResult<PlatformMetricsDto>> GetPlatformMetricsAsync(
        CancellationToken cancellationToken = default)
    {
        var total = await dbContext.Tenants.CountAsync(cancellationToken);
        var active = await dbContext.Tenants.CountAsync(t => t.IsActive, cancellationToken);
        return OperationResult<PlatformMetricsDto>.Success(new PlatformMetricsDto(
            total, active, total - active, DateTimeOffset.UtcNow, dbContext.DatabaseProvider));
    }

    public async Task<OperationResult<TenantSummaryDto>> CreateTenantAsync(
        CreateTenantRequest request,
        CancellationToken cancellationToken = default)
    {
        var company = request.CompanyName?.Trim() ?? string.Empty;
        if (company.Length < 2)
            return Fail<TenantSummaryDto>(OperationError.Validation("O nome da empresa deve ter pelo menos 2 caracteres."));

        var displayName = request.OwnerDisplayName?.Trim() ?? string.Empty;
        if (displayName.Length < 2)
            return Fail<TenantSummaryDto>(OperationError.Validation("O nome do usuário deve ter pelo menos 2 caracteres."));

        var email = request.OwnerEmail?.Trim().ToLowerInvariant() ?? string.Empty;
        if (!email.Contains('@') || email.Length > 256)
            return Fail<TenantSummaryDto>(OperationError.Validation("Informe um endereço de e-mail válido."));

        if (string.IsNullOrEmpty(request.OwnerPassword) || request.OwnerPassword.Length < MinPasswordLength)
            return Fail<TenantSummaryDto>(OperationError.Validation($"A senha deve ter pelo menos {MinPasswordLength} caracteres."));

        var primary = string.IsNullOrWhiteSpace(request.PrimaryColorHex)
            ? DefaultPrimaryColorHex
            : request.PrimaryColorHex.Trim().ToLowerInvariant();
        if (!HexColorRegex().IsMatch(primary))
            return Fail<TenantSummaryDto>(OperationError.Validation("A cor primária deve estar no formato #RRGGBB."));

        var secondary = string.IsNullOrWhiteSpace(request.SecondaryColorHex)
            ? null : request.SecondaryColorHex.Trim().ToLowerInvariant();
        if (secondary is not null && !HexColorRegex().IsMatch(secondary))
            return Fail<TenantSummaryDto>(OperationError.Validation("A cor secundária deve estar no formato #RRGGBB."));

        var themeMode = request.ThemeMode ?? DefaultThemeMode;
        if (!IsValidTheme(themeMode))
            return Fail<TenantSummaryDto>(OperationError.Validation("O tema deve ser dark ou light."));

        if (await dbContext.Accounts.AnyAsync(a => a.Email.ToLower() == email, cancellationToken))
            return Fail<TenantSummaryDto>(new OperationError("conflict", "Já existe uma conta cadastrada com este e-mail."));

        var baseSlug = GenerateSlug(company);
        var slug = baseSlug;
        var suffix = 1;
        while (await dbContext.Tenants.AnyAsync(t => t.Slug == slug, cancellationToken))
        {
            suffix++;
            slug = $"{baseSlug}-{suffix}";
        }

        var cred = passwordHasher.HashPassword(request.OwnerPassword);

        var plan = request.Plan ?? PlanTier.Basic;
        var modules = PlanCatalog.EnsureCoreProduct(request.EnabledModules ?? PlanCatalog.GetDefaultModulesForTier(plan));

        var tenant = new Tenant(Guid.NewGuid())
        {
            Name = company,
            Slug = slug,
            PrimaryEmail = email,
            IsActive = true,
            PrimaryColorHex = primary,
            SecondaryColorHex = secondary,
            ThemeMode = themeMode,
            Plan = plan,
            EnabledModules = modules
        };
        dbContext.Tenants.Add(tenant);

        var account = new Account(Guid.NewGuid())
        {
            Email = email,
            DisplayName = displayName,
            Status = AccountStatus.Active,
            PlatformRole = PlatformAccessRole.None,
            PasswordHash = cred.HashBase64,
            PasswordSalt = cred.SaltBase64,
            PasswordIterations = cred.Iterations,
            ActivatedAtUtc = DateTime.UtcNow
        };
        dbContext.Accounts.Add(account);

        dbContext.Memberships.Add(new TenantMembership(Guid.NewGuid())
        {
            AccountId = account.Id,
            Account = account,
            TenantId = tenant.Id,
            Tenant = tenant,
            Role = TenantAccessRole.Admin,
            IsPrimary = true,
            IsActive = true
        });

        // Seed default 4-stage commercial pipeline for the new tenant
        var defaultPipeline = new Pipeline("Pipeline Comercial")
        {
            TenantId = tenant.Id
        };
        // The SuperAdmin has no tenant in context, so stages must be stamped explicitly.
        string[] stageNames = ["Novo", "Qualificação", "Proposta", "Fechamento"];
        for (var order = 0; order < stageNames.Length; order++)
            defaultPipeline.AddStage(stageNames[order], order).TenantId = tenant.Id;
        dbContext.Pipelines.Add(defaultPipeline);

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult<TenantSummaryDto>.Success(ToSummary(tenant));
    }

    public async Task<OperationResult<List<TenantSummaryDto>>> ListTenantsAsync(
        CancellationToken cancellationToken = default)
    {
        var tenants = await dbContext.Tenants
            .AsNoTracking()
            .OrderBy(t => t.Name)
            .ToListAsync(cancellationToken);

        return OperationResult<List<TenantSummaryDto>>.Success(tenants.Select(ToSummary).ToList());
    }

    public async Task<OperationResult<TenantBrandingDto>> GetBrandingAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default)
    {
        var tenant = await dbContext.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        return tenant is null
            ? Fail<TenantBrandingDto>(new OperationError("not_found", "Tenant não encontrado."))
            : OperationResult<TenantBrandingDto>.Success(ToBranding(tenant));
    }

    public async Task<OperationResult<TenantBrandingDto>> UpdateBrandingAsync(
        Guid tenantId,
        UpdateTenantBrandingRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenant = await dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return Fail<TenantBrandingDto>(new OperationError("not_found", "Tenant não encontrado."));

        if (string.IsNullOrWhiteSpace(request.PrimaryColorHex) || !HexColorRegex().IsMatch(request.PrimaryColorHex.Trim()))
            return Fail<TenantBrandingDto>(OperationError.Validation("A cor primária deve estar no formato #RRGGBB."));

        var secondary = string.IsNullOrWhiteSpace(request.SecondaryColorHex) ? null : request.SecondaryColorHex.Trim();
        if (secondary is not null && !HexColorRegex().IsMatch(secondary))
            return Fail<TenantBrandingDto>(OperationError.Validation("A cor secundária deve estar no formato #RRGGBB."));

        var themeMode = request.ThemeMode ?? tenant.ThemeMode;
        if (!IsValidTheme(themeMode))
            return Fail<TenantBrandingDto>(OperationError.Validation("O tema deve ser dark ou light."));

        var logo = string.IsNullOrWhiteSpace(request.LogoUrl) ? null : request.LogoUrl.Trim();
        if (logo is not null &&
            (logo.Length > 2048 ||
             !Uri.TryCreate(logo, UriKind.Absolute, out var uri) ||
             (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)))
        {
            return Fail<TenantBrandingDto>(OperationError.Validation("A URL do logo deve ser http(s) absoluta."));
        }

        tenant.PrimaryColorHex = request.PrimaryColorHex.Trim().ToLowerInvariant();
        tenant.SecondaryColorHex = secondary?.ToLowerInvariant();
        tenant.LogoUrl = logo;
        tenant.ThemeMode = themeMode;

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult<TenantBrandingDto>.Success(ToBranding(tenant));
    }

    public async Task<OperationResult<TenantBrandingDto>> UpdateCatalogAppearanceAsync(
        Guid tenantId,
        string? catalogPrimaryColorHex,
        string? catalogThemeMode,
        string? whatsappNumber = null,
        CancellationToken cancellationToken = default)
    {
        var tenant = await dbContext.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return Fail<TenantBrandingDto>(new OperationError("not_found", "Tenant não encontrado."));

        var whatsappDigits = new string((whatsappNumber ?? string.Empty).Where(char.IsDigit).ToArray());
        if (whatsappDigits.Length != 0 && (whatsappDigits.Length < 10 || whatsappDigits.Length > 13))
            return Fail<TenantBrandingDto>(OperationError.Validation("O WhatsApp deve ter DDD + número (10 a 13 dígitos)."));
        if (whatsappDigits.Length is 10 or 11) whatsappDigits = "55" + whatsappDigits;

        var color = string.IsNullOrWhiteSpace(catalogPrimaryColorHex) ? null : catalogPrimaryColorHex.Trim();
        if (color is not null && !HexColorRegex().IsMatch(color))
            return Fail<TenantBrandingDto>(OperationError.Validation("A cor do catálogo deve estar no formato #RRGGBB."));

        var theme = string.IsNullOrWhiteSpace(catalogThemeMode) ? null : catalogThemeMode.Trim().ToLowerInvariant();
        if (theme is not null && !IsValidTheme(theme))
            return Fail<TenantBrandingDto>(OperationError.Validation("O tema do catálogo deve ser dark ou light."));

        // Brand colors are a Pro feature: Start keeps whatever is saved but cannot change it.
        if (!string.Equals(color, tenant.CatalogPrimaryColorHex, StringComparison.OrdinalIgnoreCase) && !tenant.HasModuleAccess(PlanModule.BrandColors))
            return Fail<TenantBrandingDto>(OperationError.Validation("A cor da marca na vitrine está no plano Pro ou Enterprise."));

        tenant.CatalogPrimaryColorHex = color?.ToLowerInvariant();
        tenant.CatalogThemeMode = theme;
        tenant.WhatsappNumber = whatsappDigits.Length == 0 ? null : whatsappDigits;
        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult<TenantBrandingDto>.Success(ToBranding(tenant));
    }

    public async Task<OperationResult<TenantSummaryDto>> UpdatePlanAsync(
        Guid tenantId,
        UpdateTenantPlanRequest request,
        CancellationToken cancellationToken = default)
    {
        var tenant = await dbContext.Tenants
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);

        if (tenant is null)
            return Fail<TenantSummaryDto>(OperationError.NotFound("Tenant não encontrado."));

        tenant.ChangePlan(request.Plan, request.EnabledModules);

        await dbContext.SaveChangesAsync(cancellationToken);
        return OperationResult<TenantSummaryDto>.Success(ToSummary(tenant));
    }

    private static TenantSummaryDto ToSummary(Tenant t) =>
        new(t.Id, t.Name, t.Slug, t.PrimaryEmail, t.IsActive, t.CreatedAtUtc, ToBranding(t), t.Plan, t.EnabledModules);

    private static OperationResult<T> Fail<T>(OperationError error) => OperationResult<T>.Failure(error);

    private static string GenerateSlug(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        }

        var clean = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        clean = Regex.Replace(clean, @"[^a-z0-9\s-]", "");
        clean = Regex.Replace(clean, @"[\s-]+", "-").Trim('-');

        return string.IsNullOrWhiteSpace(clean) ? "tenant-" + Guid.NewGuid().ToString("N")[..8] : clean;
    }
}
