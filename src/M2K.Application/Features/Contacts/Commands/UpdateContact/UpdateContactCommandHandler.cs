using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Contacts.Commands.UpdateContact;

public class UpdateContactCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<UpdateContactCommand, OperationResult<Unit>>
{
    public async Task<OperationResult<Unit>> Handle(UpdateContactCommand request, CancellationToken cancellationToken)
    {
        var contact = await db.Contacts.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
        if (contact is null)
        {
            return OperationResult<Unit>.Failure(
                OperationError.NotFound($"Contact with ID '{request.Id}' was not found."));
        }

        if (request.OrganizationId.HasValue)
        {
            var orgExists = await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken);
            if (!orgExists)
            {
                return OperationResult<Unit>.Failure(
                    OperationError.Validation("The specified organization does not exist in the current tenant."));
            }
        }

        contact.UpdateDetails(request.Name, request.Email, request.Phone);
        contact.AssignToOrganization(request.OrganizationId);

        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.contact.update",
            resourceType: "Contact",
            resourceId: contact.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = contact.Name,
                ["email"] = contact.Email,
                ["organizationId"] = contact.OrganizationId
            },
            cancellationToken: cancellationToken);

        return OperationResult<Unit>.Success(Unit.Value);
    }
}
