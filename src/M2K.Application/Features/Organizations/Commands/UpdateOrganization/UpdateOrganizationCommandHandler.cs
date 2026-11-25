using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Organizations.Commands.UpdateOrganization;

public class UpdateOrganizationCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<UpdateOrganizationCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(UpdateOrganizationCommand request, CancellationToken cancellationToken)
    {
        var org = await db.Organizations.FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);
        if (org is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Organization with ID '{request.Id}' was not found."));
        }

        org.UpdateInfo(request.Name, request.Industry, request.Website);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.organization.update",
            resourceType: "Organization",
            resourceId: org.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = org.Name,
                ["industry"] = org.Industry,
                ["website"] = org.Website
            },
            cancellationToken: cancellationToken);

        return OperationResult<Unit>.Success(Unit.Value);
    }
}
