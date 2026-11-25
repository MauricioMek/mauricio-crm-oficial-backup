using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Tasks.Commands.CreateTask;

public class CreateTaskCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreateTaskCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateTaskCommand request, CancellationToken cancellationToken)
    {
        if (request.LeadId.HasValue && !await db.Leads.AnyAsync(l => l.Id == request.LeadId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified lead does not exist in the current tenant."));
        }

        if (request.ContactId.HasValue && !await db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified contact does not exist in the current tenant."));
        }

        if (request.OpportunityId.HasValue && !await db.Opportunities.AnyAsync(o => o.Id == request.OpportunityId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified opportunity does not exist in the current tenant."));
        }

        if (request.OrganizationId.HasValue && !await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken))
        {
            return OperationResult<Guid>.Failure(OperationError.Validation("The specified organization does not exist in the current tenant."));
        }

        var task = new CrmTask(
            request.Title,
            request.Description,
            request.Priority,
            request.DueAt,
            request.AssignedToId,
            request.LeadId,
            request.ContactId,
            request.OpportunityId,
            request.OrganizationId);

        db.Tasks.Add(task);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.task.create",
            resourceType: "CrmTask",
            resourceId: task.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["title"] = task.Title,
                ["status"] = task.Status.ToString(),
                ["priority"] = task.Priority.ToString(),
                ["dueAt"] = task.DueAt.ToString("o"),
                ["assignedToId"] = task.AssignedToId
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(task.Id);
    }
}
