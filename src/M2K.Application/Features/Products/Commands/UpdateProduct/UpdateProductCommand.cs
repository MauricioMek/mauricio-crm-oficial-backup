using FluentValidation;
using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Categories;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.UpdateProduct;

public record UpdateProductCommand(
    Guid Id,
    string Name,
    string Sku,
    string Category,
    ProductType Type,
    decimal UnitPrice,
    string Currency,
    string BillingCycle,
    string? Description,
    string? ImageUrl = null,
    string? AccentLabel = null,
    int? DisplayOrder = null,
    int? EstimatedDurationMinutes = null,
    IReadOnlyList<string>? ServiceModalities = null,
    string? PreparationNotes = null) : IRequest<OperationResult>;

// Showcase fields on update: null keeps the current value, so a client that only knows the classic fields never
// wipes a picture. To clear: send "" for ImageUrl/AccentLabel/PreparationNotes and 0 for EstimatedDurationMinutes.
// ServiceModalities null keeps the current ones; a service always keeps at least one.
public class UpdateProductCommandValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductCommandValidator()
    {
        RuleFor(x => x.ImageUrl).MaximumLength(Product.MaxImageUrlLength);
        RuleFor(x => x.AccentLabel).MaximumLength(Product.MaxAccentLabelLength);
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, Product.MaxDisplayOrder).When(x => x.DisplayOrder.HasValue);
        RuleFor(x => x.EstimatedDurationMinutes).InclusiveBetween(0, Product.MaxDurationMinutes).When(x => x.EstimatedDurationMinutes.HasValue);
        RuleFor(x => x.PreparationNotes).MaximumLength(Product.MaxPreparationNotesLength);
    }
}

public class UpdateProductCommandHandler(
    IApplicationDbContext db,
    ITenantContext tenantContext,
    IProductImageStorage imageStorage,
    IAuditService auditService) : IRequestHandler<UpdateProductCommand, OperationResult>
{
    public async Task<OperationResult> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
        {
            return OperationResult.Failure(OperationError.Unauthorized("A valid tenant context is required."));
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == request.Id, cancellationToken);
        if (product == null)
        {
            return OperationResult.Failure(OperationError.NotFound("Product not found."));
        }

        string? newImage = product.ImageUrl;
        if (request.ImageUrl is not null)
        {
            if (!ProductImageRules.TryNormalizeUrl(request.ImageUrl, tenantId, Product.MaxImageUrlLength, out newImage, out var imageError))
            {
                return OperationResult.Failure(OperationError.Validation(imageError!));
            }
        }

        if (request.EstimatedDurationMinutes is > 0 && request.Type != ProductType.Service)
        {
            return OperationResult.Failure(OperationError.Validation("A duração estimada só se aplica a serviços."));
        }

        var modalities = ServiceModality.None;
        if (request.Type == ProductType.Service && request.ServiceModalities is not null)
        {
            if (!ServiceModalityMap.TryParse(request.ServiceModalities, out modalities, out var modalityError))
            {
                return OperationResult.Failure(OperationError.Validation(modalityError!));
            }

            if (modalities == ServiceModality.None)
            {
                return OperationResult.Failure(OperationError.Validation("Informe ao menos uma modalidade: presencial, online ou domicílio."));
            }
        }

        if (request.Type != ProductType.Service
            && ((request.ServiceModalities?.Count ?? 0) > 0 || !string.IsNullOrWhiteSpace(request.PreparationNotes)))
        {
            return OperationResult.Failure(OperationError.Validation("Modalidade e orientações só se aplicam a serviços."));
        }

        var sku = request.Sku.Trim().ToUpperInvariant();
        var skuConflict = await db.Products.AnyAsync(p => p.Sku == sku && p.Id != request.Id, cancellationToken);
        if (skuConflict)
        {
            return OperationResult.Failure(OperationError.Conflict("Another product with this SKU/Code already exists in the current tenant."));
        }

        var previousImage = product.ImageUrl;
        product.Update(request.Name, sku, request.Category, request.Type, request.UnitPrice, request.Currency, request.BillingCycle, request.Description);

        // Update() already dropped the duration when the type is no longer Service, so "keep" reads the current value.
        int? duration = request.EstimatedDurationMinutes switch
        {
            null => product.EstimatedDurationMinutes,
            0 => null,
            var minutes => minutes
        };
        product.UpdateShowcase(
            newImage,
            request.AccentLabel is null ? product.AccentLabel : request.AccentLabel,
            request.DisplayOrder ?? product.DisplayOrder,
            duration);

        if (product.Type == ProductType.Service)
        {
            // Keep the current modalities unless new ones came; a product that just became a service starts as "presencial".
            var finalModalities = request.ServiceModalities is not null
                ? modalities
                : (product.ServiceModalities == ServiceModality.None ? ServiceModality.InPerson : product.ServiceModalities);
            var notes = request.PreparationNotes is null ? product.PreparationNotes : request.PreparationNotes;
            product.SetServiceDetails(finalModalities, notes);
        }

        await CategoryLinker.LinkByNameAsync(db, product, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);

        // The picture was replaced or cleared: free the old file (only own-tenant uploads are ever deleted).
        if (!string.Equals(previousImage, product.ImageUrl, StringComparison.Ordinal))
        {
            await imageStorage.DeleteAsync(tenantId, previousImage, cancellationToken);
        }

        await auditService.RecordAsync(
            action: "crm.product.update",
            resourceType: "Product",
            resourceId: product.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = product.Name,
                ["sku"] = product.Sku
            },
            cancellationToken: cancellationToken);

        return OperationResult.Success();
    }
}
