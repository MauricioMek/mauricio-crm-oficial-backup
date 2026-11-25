using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using M2K.Application.Features.Automation.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Automation.Queries.GetOutboxMessages;

public record GetOutboxMessagesQuery(
    OutboxMessageStatus? Status = null,
    int PageNumber = 1,
    int PageSize = 30) : IRequest<OperationResult<PagedResult<OutboxMessageDto>>>;

public class GetOutboxMessagesQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetOutboxMessagesQuery, OperationResult<PagedResult<OutboxMessageDto>>>
{
    public async Task<OperationResult<PagedResult<OutboxMessageDto>>> Handle(
        GetOutboxMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.OutboxMessages.AsNoTracking();

        if (request.Status.HasValue)
        {
            query = query.Where(m => m.Status == request.Status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 30 : (request.PageSize > 100 ? 100 : request.PageSize);

        var items = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new OutboxMessageDto(
                m.Id,
                m.EventType,
                m.Payload,
                m.Status,
                m.RetryCount,
                m.ProcessedAtUtc,
                m.LastError,
                m.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<PagedResult<OutboxMessageDto>>.Success(
            new PagedResult<OutboxMessageDto>(items, totalCount, pageNumber, pageSize));
    }
}
