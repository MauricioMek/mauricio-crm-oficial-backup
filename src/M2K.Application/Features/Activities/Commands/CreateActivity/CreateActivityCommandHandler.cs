using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Activities.Commands.CreateActivity;

public class CreateActivityCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService,
    IClock clock) : IRequestHandler<CreateActivityCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateActivityCommand request, CancellationToken cancellationToken)
    {
        // 1. Lead validation
        if (request.LeadId.HasValue)
        {
            var leadExists = await db.Leads.AnyAsync(l => l.Id == request.LeadId.Value, cancellationToken);
            if (!leadExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified lead does not exist in the current tenant."));
            }
        }

        // 2. Contact validation
        if (request.ContactId.HasValue)
        {
            var contactExists = await db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, cancellationToken);
            if (!contactExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified contact does not exist in the current tenant."));
            }
        }

        // 3. Opportunity validation
        if (request.OpportunityId.HasValue)
        {
            var oppExists = await db.Opportunities.AnyAsync(o => o.Id == request.OpportunityId.Value, cancellationToken);
            if (!oppExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified opportunity does not exist in the current tenant."));
            }
        }

        // 4. Organization validation
        if (request.OrganizationId.HasValue)
        {
            var orgExists = await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken);
            if (!orgExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified organization does not exist in the current tenant."));
            }
        }

        var occurredAt = request.OccurredAt ?? clock.UtcNow;

        var activity = new Activity(
            request.Type,
            request.Title,
            request.Description,
            occurredAt,
            request.LeadId,
            request.ContactId,
            request.OpportunityId,
            request.OrganizationId);

        db.Activities.Add(activity);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.activity.create",
            resourceType: "Activity",
            resourceId: activity.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["type"] = activity.Type.ToString(),
                ["title"] = activity.Title,
                ["leadId"] = activity.LeadId,
                ["contactId"] = activity.ContactId,
                ["opportunityId"] = activity.OpportunityId,
                ["organizationId"] = activity.OrganizationId
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(activity.Id);
    }
}
