using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using M2K.Application.Features.Ai.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Ai.Queries.GetAiHistory;

public record GetAiHistoryQuery(
    Guid? LeadId = null,
    string? Feature = null,
    int PageNumber = 1,
    int PageSize = 30) : IRequest<OperationResult<PagedResult<AiInteractionLogDto>>>;

public class GetAiHistoryQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetAiHistoryQuery, OperationResult<PagedResult<AiInteractionLogDto>>>
{
    public async Task<OperationResult<PagedResult<AiInteractionLogDto>>> Handle(
        GetAiHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.AiInteractionLogs.AsNoTracking();

        if (request.LeadId.HasValue && request.LeadId.Value != Guid.Empty)
        {
            query = query.Where(l => l.LeadId == request.LeadId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Feature))
        {
            query = query.Where(l => l.Feature == request.Feature.Trim());
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 30 : (request.PageSize > 100 ? 100 : request.PageSize);

        var items = await query
            .OrderByDescending(l => l.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new AiInteractionLogDto(
                l.Id,
                l.Feature,
                l.Prompt,
                l.Response,
                l.TokensUsed,
                l.LatencyMs,
                l.LeadId,
                l.ContactId,
                l.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<PagedResult<AiInteractionLogDto>>.Success(
            new PagedResult<AiInteractionLogDto>(items, totalCount, pageNumber, pageSize));
    }
}
