using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;

namespace M2K.Application.Features.Organizations.Commands.CreateOrganization;

public class CreateOrganizationCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreateOrganizationCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var org = new Organization(request.Name, request.Industry, request.Website);
        db.Organizations.Add(org);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.organization.create",
            resourceType: "Organization",
            resourceId: org.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = org.Name,
                ["industry"] = org.Industry,
                ["website"] = org.Website
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(org.Id);
    }
}
