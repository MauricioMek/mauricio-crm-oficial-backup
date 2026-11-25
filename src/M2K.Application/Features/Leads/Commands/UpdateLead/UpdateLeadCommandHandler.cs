using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Leads.Commands.UpdateLead;

public class UpdateLeadCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<UpdateLeadCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(UpdateLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = await db.Leads.FirstOrDefaultAsync(l => l.Id == request.Id, cancellationToken);
        if (lead is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Lead with ID '{request.Id}' was not found."));
        }

        lead.UpdateDetails(request.Name, request.Email, request.Phone, request.CompanyName, request.Notes);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.lead.update",
            resourceType: "Lead",
            resourceId: lead.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = lead.Name,
                ["email"] = lead.Email,
                ["phone"] = lead.Phone,
                ["companyName"] = lead.CompanyName
            },
            cancellationToken: cancellationToken);

        return OperationResult<Unit>.Success(Unit.Value);
    }
}
