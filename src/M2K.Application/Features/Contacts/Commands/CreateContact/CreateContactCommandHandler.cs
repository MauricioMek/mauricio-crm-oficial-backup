using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Contacts.Commands.CreateContact;

public class CreateContactCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreateContactCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateContactCommand request, CancellationToken cancellationToken)
    {
        if (request.OrganizationId.HasValue)
        {
            var orgExists = await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken);
            if (!orgExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified organization does not exist in the current tenant."));
            }
        }

        var contact = new Contact(request.Name, request.Email, request.Phone, request.OrganizationId);
        db.Contacts.Add(contact);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.contact.create",
            resourceType: "Contact",
            resourceId: contact.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = contact.Name,
                ["email"] = contact.Email,
                ["organizationId"] = contact.OrganizationId
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(contact.Id);
    }
}
