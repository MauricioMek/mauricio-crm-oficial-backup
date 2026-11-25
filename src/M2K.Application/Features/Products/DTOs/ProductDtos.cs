using M2K.Domain.Enums;

namespace M2K.Application.Features.Products.DTOs;

public record ProductSummaryDto(
    Guid Id,
    string Name,
    string Sku,
    string Category,
    ProductType Type,
    decimal UnitPrice,
    string Currency,
    string BillingCycle,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    string? ImageUrl = null,
    string? AccentLabel = null,
    int DisplayOrder = 0,
    int? EstimatedDurationMinutes = null,
    Guid? CategoryId = null,
    IReadOnlyList<string>? ServiceModalities = null,
    string? PreparationNotes = null);

public record ProductDetailDto(
    Guid Id,
    string Name,
    string Sku,
    string Category,
    ProductType Type,
    decimal UnitPrice,
    string Currency,
    string BillingCycle,
    string? Description,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    string? CreatedBy,
    DateTimeOffset? UpdatedAtUtc,
    string? UpdatedBy,
    string? ImageUrl = null,
    string? AccentLabel = null,
    int DisplayOrder = 0,
    int? EstimatedDurationMinutes = null,
    Guid? CategoryId = null,
    IReadOnlyList<string>? ServiceModalities = null,
    string? PreparationNotes = null);

public record OpportunityProductItemDto(
    Guid Id,
    Guid OpportunityId,
    Guid ProductId,
    string ProductName,
    string ProductSku,
    decimal Quantity,
    decimal UnitPrice,
    string Currency,
    decimal TotalAmount,
    string? Notes,
    DateTimeOffset CreatedAtUtc);
