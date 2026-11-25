using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using M2K.Application.Features.Products.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Products.Queries.GetProducts;

public record GetProductsQuery : PagedRequest, IRequest<OperationResult<PagedResult<ProductSummaryDto>>>
{
    public string? SearchTerm { get; init; }
    public string? Category { get; init; }
    public ProductType? Type { get; init; }
    public bool? ActiveOnly { get; init; }
}

public class GetProductsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetProductsQuery, OperationResult<PagedResult<ProductSummaryDto>>>
{
    public async Task<OperationResult<PagedResult<ProductSummaryDto>>> Handle(
        GetProductsQuery request,
        CancellationToken cancellationToken)
    {
        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 10 : (request.PageSize > 100 ? 100 : request.PageSize);

        var query = db.Products.AsNoTracking().AsQueryable();

        if (request.ActiveOnly.HasValue && request.ActiveOnly.Value)
        {
            query = query.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(request.Category))
        {
            query = query.Where(p => p.Category == request.Category.Trim());
        }

        if (request.Type.HasValue)
        {
            query = query.Where(p => p.Type == request.Type.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var term = request.SearchTerm.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term) ||
                                     p.Sku.ToLower().Contains(term) ||
                                     (p.Description != null && p.Description.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var rows = await query
            .OrderBy(p => p.DisplayOrder)
            .ThenBy(p => p.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.ServiceModalities,
                Dto = new ProductSummaryDto(
                p.Id,
                p.Name,
                p.Sku,
                p.Category,
                p.Type,
                p.UnitPrice,
                p.Currency,
                p.BillingCycle,
                p.IsActive,
                p.CreatedAtUtc,
                p.ImageUrl,
                p.AccentLabel,
                p.DisplayOrder,
                p.EstimatedDurationMinutes,
                p.CategoryId,
                null,
                p.PreparationNotes)
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => r.Dto with { ServiceModalities = ServiceModalityMap.ToNames(r.ServiceModalities) })
            .ToList();

        var pagedResult = new PagedResult<ProductSummaryDto>(items, totalCount, pageNumber, pageSize);
        return OperationResult<PagedResult<ProductSummaryDto>>.Success(pagedResult);
    }
}
