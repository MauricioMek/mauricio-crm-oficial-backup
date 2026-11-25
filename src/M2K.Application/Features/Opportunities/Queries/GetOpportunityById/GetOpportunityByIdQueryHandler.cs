using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Opportunities.Queries.GetOpportunityById;

public class GetOpportunityByIdQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetOpportunityByIdQuery, OperationResult<OpportunityDetailDto>>
{
    public async Task<OperationResult<OpportunityDetailDto>> Handle(
        GetOpportunityByIdQuery request,
        CancellationToken cancellationToken)
    {
        var opp = await db.Opportunities.AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == request.Id, cancellationToken);

        if (opp is null)
        {
            return OperationResult<OpportunityDetailDto>.Failure(
                OperationError.NotFound($"Opportunity with ID '{request.Id}' was not found."));
        }

        string? pipelineName = await db.Pipelines.AsNoTracking()
            .Where(p => p.Id == opp.PipelineId)
            .Select(p => p.Name)
            .FirstOrDefaultAsync(cancellationToken);

        string? stageName = await db.PipelineStages.AsNoTracking()
            .Where(s => s.Id == opp.PipelineStageId)
            .Select(s => s.Name)
            .FirstOrDefaultAsync(cancellationToken);

        string? leadName = opp.LeadId.HasValue
            ? await db.Leads.AsNoTracking().Where(l => l.Id == opp.LeadId.Value).Select(l => l.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        var leadInfo = opp.LeadId.HasValue
            ? await db.Leads.AsNoTracking().Where(l => l.Id == opp.LeadId.Value).Select(l => new { l.Phone, l.Source }).FirstOrDefaultAsync(cancellationToken)
            : null;

        string? contactName = opp.ContactId.HasValue
            ? await db.Contacts.AsNoTracking().Where(c => c.Id == opp.ContactId.Value).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        string? organizationName = opp.OrganizationId.HasValue
            ? await db.Organizations.AsNoTracking().Where(o => o.Id == opp.OrganizationId.Value).Select(o => o.Name).FirstOrDefaultAsync(cancellationToken)
            : null;

        var activities = await db.Activities.AsNoTracking()
            .Where(a => a.OpportunityId == opp.Id)
            .OrderByDescending(a => a.OccurredAt)
            .Take(20)
            .Select(a => new OpportunityActivitySummaryDto(a.Id, a.Type.ToString(), a.Title, a.Description, a.OccurredAt))
            .ToListAsync(cancellationToken);

        var dto = new OpportunityDetailDto(
            opp.Id,
            opp.Name,
            opp.Amount,
            opp.Currency,
            opp.Status,
            opp.PipelineId,
            pipelineName,
            opp.PipelineStageId,
            stageName,
            opp.LeadId,
            leadName,
            opp.ContactId,
            contactName,
            opp.OrganizationId,
            organizationName,
            activities,
            opp.CreatedAtUtc,
            opp.UpdatedAtUtc,
            leadInfo?.Phone,
            leadInfo?.Source);

        return OperationResult<OpportunityDetailDto>.Success(dto);
    }
}
