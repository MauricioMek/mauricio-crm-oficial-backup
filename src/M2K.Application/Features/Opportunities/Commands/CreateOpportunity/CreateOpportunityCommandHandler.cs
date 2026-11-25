using Foundation.Core.Models;
using Foundation.Domain.Primitives;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Commands.CreateOpportunity;

public class CreateOpportunityCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService) : IRequestHandler<CreateOpportunityCommand, OperationResult<Guid>>
{
    public async Task<OperationResult<Guid>> Handle(CreateOpportunityCommand request, CancellationToken cancellationToken)
    {
        // 1. Pipeline existence
        var pipeline = await db.Pipelines.FirstOrDefaultAsync(p => p.Id == request.PipelineId, cancellationToken);
        if (pipeline is null)
        {
            return OperationResult<Guid>.Failure(
                OperationError.Validation("The specified pipeline does not exist in the current tenant."));
        }

        // 2. Stage belongs to Pipeline
        var stageExists = await db.PipelineStages.AnyAsync(
            s => s.Id == request.PipelineStageId && s.PipelineId == request.PipelineId,
            cancellationToken);

        if (!stageExists)
        {
            return OperationResult<Guid>.Failure(
                OperationError.Validation("The specified pipeline stage does not exist or does not belong to the specified pipeline."));
        }

        // 3. Optional Lead existence in current tenant
        if (request.LeadId.HasValue)
        {
            var leadExists = await db.Leads.AnyAsync(l => l.Id == request.LeadId.Value, cancellationToken);
            if (!leadExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified lead does not exist in the current tenant."));
            }
        }

        // 4. Optional Contact existence in current tenant
        if (request.ContactId.HasValue)
        {
            var contactExists = await db.Contacts.AnyAsync(c => c.Id == request.ContactId.Value, cancellationToken);
            if (!contactExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified contact does not exist in the current tenant."));
            }
        }

        // 5. Optional Organization existence in current tenant
        if (request.OrganizationId.HasValue)
        {
            var orgExists = await db.Organizations.AnyAsync(o => o.Id == request.OrganizationId.Value, cancellationToken);
            if (!orgExists)
            {
                return OperationResult<Guid>.Failure(
                    OperationError.Validation("The specified organization does not exist in the current tenant."));
            }
        }

        var money = new Money(request.Amount, request.Currency);
        var opportunity = new Opportunity(
            request.Name,
            money,
            request.PipelineId,
            request.PipelineStageId,
            request.LeadId,
            request.ContactId,
            request.OrganizationId);

        db.Opportunities.Add(opportunity);
        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            action: "crm.opportunity.create",
            resourceType: "Opportunity",
            resourceId: opportunity.Id.ToString(),
            data: new Dictionary<string, object?>
            {
                ["name"] = opportunity.Name,
                ["amount"] = opportunity.Amount,
                ["currency"] = opportunity.Currency,
                ["pipelineId"] = opportunity.PipelineId,
                ["stageId"] = opportunity.PipelineStageId,
                ["status"] = opportunity.Status.ToString()
            },
            cancellationToken: cancellationToken);

        return OperationResult<Guid>.Success(opportunity.Id);
    }
}
