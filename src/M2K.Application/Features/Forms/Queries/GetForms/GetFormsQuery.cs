using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Forms.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Forms.Queries.GetForms;

public record GetFormsQuery(bool? ActiveOnly = null) : IRequest<OperationResult<IReadOnlyList<FormSummaryDto>>>;

public class GetFormsQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetFormsQuery, OperationResult<IReadOnlyList<FormSummaryDto>>>
{
    public async Task<OperationResult<IReadOnlyList<FormSummaryDto>>> Handle(
        GetFormsQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Forms.AsNoTracking().AsQueryable();

        if (request.ActiveOnly.HasValue && request.ActiveOnly.Value)
        {
            query = query.Where(f => f.IsActive);
        }

        var items = await query
            .OrderByDescending(f => f.CreatedAtUtc)
            .Select(f => new FormSummaryDto(
                f.Id,
                f.Title,
                f.Slug,
                f.PublicToken,
                f.IsActive,
                f.SubmissionsCount,
                f.TargetPipelineId,
                f.TargetStageId,
                f.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<IReadOnlyList<FormSummaryDto>>.Success(items);
    }
}
