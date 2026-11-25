using Foundation.Core.Models;
using M2K.Domain.Enums;

namespace M2K.Application.Common.Interfaces;

public record TenantBrandingDto(string PrimaryColorHex, string? SecondaryColorHex, string? LogoUrl, string ThemeMode, string? CatalogPrimaryColorHex = null, string? CatalogThemeMode = null, string? WhatsappNumber = null);

public record UpdateTenantBrandingRequest(string? PrimaryColorHex, string? SecondaryColorHex, string? LogoUrl, string? ThemeMode = null);

public record UpdateTenantPlanRequest(PlanTier Plan, PlanModule? EnabledModules = null);

public record CreateTenantRequest(
    string CompanyName,
    string OwnerEmail,
    string OwnerDisplayName,
    string OwnerPassword,
    string? PrimaryColorHex = null,
    string? ThemeMode = null,
    string? SecondaryColorHex = null,
    PlanTier? Plan = null,
    PlanModule? EnabledModules = null);

public record TenantSummaryDto(
    Guid Id,
    string Name,
    string Slug,
    string? PrimaryEmail,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    TenantBrandingDto Branding,
    PlanTier Plan,
    PlanModule EnabledModules);

public record PlatformMetricsDto(
    int TotalTenants,
    int ActiveTenants,
    int SuspendedTenants,
    DateTimeOffset ServerTimeUtc,
    string DatabaseProvider);

/// <summary>
/// Platform-level (SuperAdmin) tenant provisioning and white-label branding.
/// Callers must already be authorized as PlatformAdmin.
/// </summary>
public interface ITenantAdminService
{
    Task<OperationResult<PlatformMetricsDto>> GetPlatformMetricsAsync(
        CancellationToken cancellationToken = default);

    Task<OperationResult<TenantSummaryDto>> CreateTenantAsync(
        CreateTenantRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult<List<TenantSummaryDto>>> ListTenantsAsync(
        CancellationToken cancellationToken = default);

    Task<OperationResult<TenantBrandingDto>> GetBrandingAsync(
        Guid tenantId,
        CancellationToken cancellationToken = default);

    Task<OperationResult<TenantBrandingDto>> UpdateBrandingAsync(
        Guid tenantId,
        UpdateTenantBrandingRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>Sets (or clears, when empty) the public catalog color, theme and official WhatsApp of one tenant.</summary>
    Task<OperationResult<TenantBrandingDto>> UpdateCatalogAppearanceAsync(
        Guid tenantId,
        string? catalogPrimaryColorHex,
        string? catalogThemeMode,
        string? whatsappNumber = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult<TenantSummaryDto>> UpdatePlanAsync(
        Guid tenantId,
        UpdateTenantPlanRequest request,
        CancellationToken cancellationToken = default);
}
