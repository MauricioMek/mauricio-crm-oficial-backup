using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Catalog.Public.GetPublicCatalog;

public record PublicCatalogProductDto(
    Guid Id,
    string Name,
    string? Description,
    string Category,
    decimal UnitPrice,
    string Currency,
    string? ImageUrl = null,
    string? AccentLabel = null,
    int? EstimatedDurationMinutes = null,
    ProductType Type = ProductType.Product,
    string? PreparationNotes = null,
    ServiceModality ServiceModalities = ServiceModality.None);

/// <summary>What the checkout needs to know, read live from the tenant: delivery availability, pickup point, waits and opening state.</summary>
public record PublicCatalogCategoryDto(Guid Id, string Name, string? ImageUrl, int DisplayOrder);

public record PublicCatalogFulfillmentDto(
    bool DeliveryAvailable,
    string? PickupAddress,
    int? PickupMinutes,
    int? DeliveryMinutes,
    bool? IsOpenNow);

public record PublicCatalogDto(
    Guid TenantId,
    string Name,
    string Slug,
    string PrimaryColorHex,
    string? SecondaryColorHex,
    string? LogoUrl,
    string? WhatsappNumber,
    string ThemeMode,
    IReadOnlyList<PublicCatalogProductDto> Products,
    PublicCatalogFulfillmentDto? Fulfillment = null,
    IReadOnlyList<PublicCatalogCategoryDto>? Categories = null);

public record GetPublicCatalogQuery(string Identifier) : IRequest<OperationResult<PublicCatalogDto>>;

public class GetPublicCatalogQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPublicCatalogQuery, OperationResult<PublicCatalogDto>>
{
    public async Task<OperationResult<PublicCatalogDto>> Handle(
        GetPublicCatalogQuery request,
        CancellationToken cancellationToken)
    {
        var identifier = request.Identifier.Trim();
        var tenants = db.Tenants.AsNoTracking().Where(t => t.IsActive);
        var tenant = Guid.TryParse(identifier, out var tenantId)
            ? await tenants.FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken)
            : await tenants.FirstOrDefaultAsync(t => t.Slug == identifier.ToLowerInvariant(), cancellationToken);

        if (tenant is null)
        {
            return OperationResult<PublicCatalogDto>.Failure(
                OperationError.NotFound("Catálogo não encontrado."));
        }

        var products = await db.Products
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(p => p.TenantId == tenant.Id && p.IsActive)
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.Category)
            .ThenBy(p => p.Name)
            .Select(p => new PublicCatalogProductDto(
                p.Id, p.Name, p.Description, p.Category, p.UnitPrice, p.Currency,
                p.ImageUrl, p.AccentLabel, p.EstimatedDurationMinutes,
                p.Type, p.PreparationNotes, p.ServiceModalities))
            .ToListAsync(cancellationToken);

        var categories = await db.ProductCategories
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.TenantId == tenant.Id && c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .Select(c => new PublicCatalogCategoryDto(c.Id, c.Name, c.ImageUrl, c.DisplayOrder))
            .ToListAsync(cancellationToken);

        return OperationResult<PublicCatalogDto>.Success(new PublicCatalogDto(
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.CatalogPrimaryColorHex ?? tenant.PrimaryColorHex,
            tenant.SecondaryColorHex,
            tenant.LogoUrl,
            tenant.WhatsappNumber,
            string.IsNullOrWhiteSpace(tenant.CatalogThemeMode)
                ? (string.IsNullOrWhiteSpace(tenant.ThemeMode) ? "dark" : tenant.ThemeMode)
                : tenant.CatalogThemeMode,
            products,
            BuildFulfillment(tenant, products.Any(p => p.Type == ProductType.Product)),
            categories));
    }

    private static PublicCatalogFulfillmentDto BuildFulfillment(Domain.Entities.Tenant tenant, bool sellsPhysicalProducts)
    {
        var deliveryConfigured = WhatsAppFreight.NormalizeZip(tenant.DeliveryOriginZipCode) is not null && tenant.DeliveryPricePerKm > 0;
        var deliveryAvailable = sellsPhysicalProducts && deliveryConfigured;
        var hasHours = !string.IsNullOrWhiteSpace(tenant.WhatsappServiceDays)
            || (!string.IsNullOrWhiteSpace(tenant.WhatsappServiceStart) && !string.IsNullOrWhiteSpace(tenant.WhatsappServiceEnd));
        bool? open = hasHours
            ? WhatsAppServiceWindow.IsOpen(tenant.WhatsappServiceDays, tenant.WhatsappServiceStart, tenant.WhatsappServiceEnd, DateTime.UtcNow)
            : null;
        return new PublicCatalogFulfillmentDto(
            deliveryAvailable,
            string.IsNullOrWhiteSpace(tenant.PickupAddress) ? null : tenant.PickupAddress.Trim(),
            sellsPhysicalProducts && tenant.PickupEstimateMinutes is > 0 ? tenant.PickupEstimateMinutes : null,
            deliveryAvailable && tenant.DeliveryEstimateMinutes is > 0 ? tenant.DeliveryEstimateMinutes : null,
            open);
    }
}
