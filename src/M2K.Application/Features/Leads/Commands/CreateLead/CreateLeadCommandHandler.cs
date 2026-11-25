using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;

namespace M2K.Application.Features.Leads.Commands.CreateLead;

public class CreateLeadCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService)
    : IRequestHandler<CreateLeadCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateLeadCommand request, CancellationToken cancellationToken)
    {
        var lead = new Lead(request.Name, request.Email, request.Phone, request.CompanyName, request.Source);
        db.Leads.Add(lead);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.lead.create",
            resourceType: "Lead",
            resourceId: lead.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = lead.Name,
                ["email"] = lead.Email,
                ["companyName"] = lead.CompanyName,
                ["source"] = lead.Source
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(lead.Id);
    }
}
