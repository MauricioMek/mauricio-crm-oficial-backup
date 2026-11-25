using FluentValidation;
using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Categories;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Commands.CreateProduct;

public record CreateProductCommand(
    string Name,
    string Sku,
    string Category,
    ProductType Type,
    decimal UnitPrice,
    string Currency = "BRL",
    string BillingCycle = "one-time",
    string? Description = null,
    string? ImageUrl = null,
    string? AccentLabel = null,
    int DisplayOrder = 0,
    int? EstimatedDurationMinutes = null,
    IReadOnlyList<string>? ServiceModalities = null,
    string? PreparationNotes = null) : IRequest<OperationResult<Guid>>;

public class CreateProductCommandValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.UnitPrice).GreaterThanOrEqualTo(0);
        RuleFor(x => x.ImageUrl).MaximumLength(Product.MaxImageUrlLength);
        RuleFor(x => x.AccentLabel).MaximumLength(Product.MaxAccentLabelLength);
        RuleFor(x => x.DisplayOrder).InclusiveBetween(0, Product.MaxDisplayOrder);
        RuleFor(x => x.EstimatedDurationMinutes).InclusiveBetween(1, Product.MaxDurationMinutes)
            .When(x => x.EstimatedDurationMinutes.HasValue);
        RuleFor(x => x.EstimatedDurationMinutes).Null()
            .When(x => x.Type != ProductType.Service)
            .WithMessage("A duração estimada só se aplica a serviços.");
        RuleFor(x => x.PreparationNotes).MaximumLength(Product.MaxPreparationNotesLength);
        RuleFor(x => x.ServiceModalities)
            .Must(list => list is null || list.Count == 0)
            .When(x => x.Type != ProductType.Service)
            .WithMessage("Modalidade e orientações só se aplicam a serviços.");
        RuleFor(x => x.PreparationNotes).Must(n => string.IsNullOrWhiteSpace(n))
            .When(x => x.Type != ProductType.Service)
            .WithMessage("Modalidade e orientações só se aplicam a serviços.");
    }
}

public class CreateProductCommandHandler(
    IApplicationDbContext db,
    ITenantContext tenantContext,
    IAuditService auditService) : IRequestHandler<CreateProductCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
        {
            return OperationResult<Guid>.Failure(OperationError.Unauthorized("A valid tenant context is required."));
        }

        if (!ProductImageRules.TryNormalizeUrl(request.ImageUrl, tenantId, Product.MaxImageUrlLength, out var imageUrl, out var imageError))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation(imageError!));
        }

        // A service always has at least one modality. Clients that do not know the field get "presencial".
        var modalities = ServiceModality.None;
        if (request.Type == ProductType.Service)
        {
            if (!ServiceModalityMap.TryParse(request.ServiceModalities, out modalities, out var modalityError))
            {
                return OperationResult<Guid>.Failure(OperationError.Validation(modalityError!));
            }

            if (modalities == ServiceModality.None)
            {
                modalities = ServiceModality.InPerson;
            }
        }

        var sku = request.Sku.Trim().ToUpperInvariant();
        var skuExists = await db.Products.AnyAsync(p => p.Sku == sku, cancellationToken);
        if (skuExists)
        {
            return OperationResult<Guid>.Failure(OperationError.Conflict("A product with this SKU/Code already exists in the current tenant."));
        }

        var product = new Product(
            request.Name,
            sku,
            request.Category,
            request.Type,
            request.UnitPrice,
            request.Currency,
            request.BillingCycle,
            request.Description,
            imageUrl,
            request.AccentLabel,
            request.DisplayOrder,
            request.EstimatedDurationMinutes);

        if (request.Type == ProductType.Service)
        {
            product.SetServiceDetails(modalities, request.PreparationNotes);
        }

        await CategoryLinker.LinkByNameAsync(db, product, cancellationToken);
        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.product.create",
            resourceType: "Product",
            resourceId: product.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = product.Name,
                ["sku"] = product.Sku,
                ["price"] = product.UnitPrice,
                ["currency"] = product.Currency,
                ["hasImage"] = product.ImageUrl is not null
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(product.Id);
    }
}
