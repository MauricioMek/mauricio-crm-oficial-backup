using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Pipelines.Queries.GetPipelines;

public class GetPipelinesQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPipelinesQuery, OperationResult<IReadOnlyList<PipelineListItemDto>>>
{
    public async Task<OperationResult<IReadOnlyList<PipelineListItemDto>>> Handle(
        GetPipelinesQuery request,
        CancellationToken cancellationToken)
    {
        var query = db.Pipelines.AsNoTracking().AsQueryable();

        if (request.ActiveOnly == true)
        {
            query = query.Where(p => p.IsActive);
        }

        var items = await query
            .OrderBy(p => p.Name)
            .Select(p => new PipelineListItemDto(
                p.Id,
                p.Name,
                p.IsActive,
                p.Stages.Count,
                p.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<IReadOnlyList<PipelineListItemDto>>.Success(items);
    }
}
