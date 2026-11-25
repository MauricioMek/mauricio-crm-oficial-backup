using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Communication.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Communication.Queries.GetMessageTemplates;

public record GetMessageTemplatesQuery(CommunicationChannel? Channel = null)
    : IRequest<OperationResult<List<MessageTemplateDto>>>;

public class GetMessageTemplatesQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetMessageTemplatesQuery, OperationResult<List<MessageTemplateDto>>>
{
    public async Task<OperationResult<List<MessageTemplateDto>>> Handle(
        GetMessageTemplatesQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.MessageTemplates.AsNoTracking();

        if (request.Channel.HasValue)
        {
            query = query.Where(t => t.Channel == request.Channel.Value);
        }

        var list = await query
            .OrderBy(t => t.Name)
            .Select(t => new MessageTemplateDto(
                t.Id,
                t.Name,
                t.Channel,
                t.Subject,
                t.Content,
                t.Category,
                t.IsActive,
                t.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<List<MessageTemplateDto>>.Success(list);
    }
}
