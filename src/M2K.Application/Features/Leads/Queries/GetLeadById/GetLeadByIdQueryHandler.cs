using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Queries.GetLeadById;

public class GetLeadByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetLeadByIdQuery, OperationResult<LeadDetailDto>>
{
    public async Task<OperationResult<LeadDetailDto>> Handle(GetLeadByIdQuery request, CancellationToken cancellationToken)
    {
        var lead = await db.Leads.AsNoTracking().FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);
        if (lead == null)
        {
            return OperationResult<LeadDetailDto>.Failure(OperationError.NotFound($"Lead with ID {request.Id} was not found."));
        }

        var messages = await db.CommunicationMessages.AsNoTracking()
            .Where(m => m.LeadId == lead.Id)
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(50)
            .Select(m => new LeadMessageDto(m.Id, m.Channel.ToString(), m.Direction.ToString(), m.Body, m.CreatedAtUtc))
            .ToListAsync(cancellationToken);
        messages.Reverse();

        var dto = new LeadDetailDto(
            lead.Id,
            lead.Name,
            lead.Email,
            lead.Phone,
            lead.CompanyName,
            lead.Status,
            lead.Notes,
            lead.CreatedAtUtc,
            lead.Source,
            messages);

        return OperationResult<LeadDetailDto>.Success(dto);
    }
}
