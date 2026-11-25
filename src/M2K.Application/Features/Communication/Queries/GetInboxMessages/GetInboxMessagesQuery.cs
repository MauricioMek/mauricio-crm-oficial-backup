using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Common.Models;
using M2K.Application.Features.Communication.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Communication.Queries.GetInboxMessages;

public record GetInboxMessagesQuery(
    CommunicationChannel? Channel = null,
    Guid? ContactId = null,
    Guid? LeadId = null,
    int PageNumber = 1,
    int PageSize = 30) : IRequest<OperationResult<PagedResult<CommunicationMessageDto>>>;

public class GetInboxMessagesQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetInboxMessagesQuery, OperationResult<PagedResult<CommunicationMessageDto>>>
{
    public async Task<OperationResult<PagedResult<CommunicationMessageDto>>> Handle(
        GetInboxMessagesQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.CommunicationMessages.AsNoTracking();

        if (request.Channel.HasValue)
        {
            query = query.Where(m => m.Channel == request.Channel.Value);
        }

        if (request.ContactId.HasValue && request.ContactId.Value != Guid.Empty)
        {
            query = query.Where(m => m.ContactId == request.ContactId.Value);
        }

        if (request.LeadId.HasValue && request.LeadId.Value != Guid.Empty)
        {
            query = query.Where(m => m.LeadId == request.LeadId.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var pageNumber = request.PageNumber <= 0 ? 1 : request.PageNumber;
        var pageSize = request.PageSize <= 0 ? 30 : (request.PageSize > 100 ? 100 : request.PageSize);

        var items = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new CommunicationMessageDto(
                m.Id,
                m.Channel,
                m.Direction,
                m.Status,
                m.Sender,
                m.Recipient,
                m.Subject,
                m.Body,
                m.ContactId,
                m.LeadId,
                m.OpportunityId,
                m.SentAtUtc,
                m.DeliveredAtUtc,
                m.ReadAtUtc,
                m.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<PagedResult<CommunicationMessageDto>>.Success(
            new PagedResult<CommunicationMessageDto>(items, totalCount, pageNumber, pageSize));
    }
}
