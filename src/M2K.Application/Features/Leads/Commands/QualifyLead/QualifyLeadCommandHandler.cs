using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Commands.QualifyLead;

public class QualifyLeadCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService)
    : IRequestHandler<QualifyLeadCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(QualifyLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);
        if (lead == null)
        {
            return OperationResult<bool>.Failure(OperationError.NotFound($"Lead with ID {request.Id} was not found."));
        }

        lead.Qualify();
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.lead.qualify",
            resourceType: "Lead",
            resourceId: lead.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["status"] = lead.Status.ToString()
            },
            cancellationToken: cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
