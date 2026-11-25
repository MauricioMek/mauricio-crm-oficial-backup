using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Pipelines.Queries.GetPipelineBoard;

public sealed class GetPipelineBoardQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetPipelineBoardQuery, OperationResult<PipelineBoardDto>>
{
    private static readonly string[] DefaultStageNames = ["Novo", "Qualificação", "Proposta", "Fechamento"];

    public async Task<OperationResult<PipelineBoardDto>> Handle(GetPipelineBoardQuery request, CancellationToken cancellationToken)
    {
        // No id => the tenant's oldest active pipeline (default board).
        var pipelineQuery = db.Pipelines.AsNoTracking();
        pipelineQuery = request.PipelineId is { } requestedId
            ? pipelineQuery.Where(p => p.Id == requestedId)
            : pipelineQuery.Where(p => p.IsActive).OrderBy(p => p.CreatedAtUtc);

        var pipeline = await pipelineQuery
            .Select(p => new { p.Id, p.Name, p.IsActive })
            .FirstOrDefaultAsync(cancellationToken);

        if (pipeline is null)
        {
            return OperationResult<PipelineBoardDto>.Failure(OperationError.NotFound(request.PipelineId is { } id
                ? $"Pipeline with ID '{id}' was not found."
                : "No active pipeline was found."));
        }

        var pipelineId = pipeline.Id;

        var cards = await (
            from opportunity in db.Opportunities.AsNoTracking()
            where opportunity.PipelineId == pipelineId
            join contact in db.Contacts.AsNoTracking() on opportunity.ContactId equals contact.Id into contacts
            from contact in contacts.DefaultIfEmpty()
            join organization in db.Organizations.AsNoTracking() on opportunity.OrganizationId equals organization.Id into organizations
            from organization in organizations.DefaultIfEmpty()
            join lead in db.Leads.AsNoTracking() on opportunity.LeadId equals lead.Id into leads
            from lead in leads.DefaultIfEmpty()
            // Orders of the catalog and loose WhatsApp chats live on the operational belt / in Clientes, not in the sales funnel.
            where lead == null || (lead.Source != "catalogo_digital" && !opportunity.Name.StartsWith("WhatsApp — "))
            select new
            {
                opportunity.PipelineStageId,
                Card = new PipelineBoardOpportunityDto(
                    opportunity.Id, opportunity.Name, opportunity.Amount, opportunity.Currency,
                    opportunity.Status.ToString(), opportunity.ContactId, contact == null ? null : contact.Name,
                    opportunity.OrganizationId, organization == null ? null : organization.Name,
                    opportunity.CreatedAtUtc, opportunity.UpdatedAtUtc,
                    opportunity.PipelineStageId, opportunity.LeadId, lead == null ? null : lead.Name,
                    lead == null ? null : lead.Phone, lead == null ? null : lead.Source)
            })
            .ToListAsync(cancellationToken);

        // Last inbound message per lead, so WhatsApp cards can preview what the customer wrote.
        var leadIds = cards.Where(x => x.Card.LeadId != null).Select(x => x.Card.LeadId!.Value).Distinct().ToList();
        var lastMessages = leadIds.Count == 0
            ? new Dictionary<Guid, string>()
            : (await db.CommunicationMessages.AsNoTracking()
                .Where(m => m.LeadId != null && leadIds.Contains(m.LeadId.Value) && m.Direction == MessageDirection.Inbound)
                .Select(m => new { LeadId = m.LeadId!.Value, m.Body, m.CreatedAtUtc })
                .ToListAsync(cancellationToken))
                .GroupBy(m => m.LeadId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.CreatedAtUtc).First().Body);
        cards = cards.Select(x => new
        {
            x.PipelineStageId,
            Card = x.Card.LeadId is { } lid && lastMessages.TryGetValue(lid, out var last)
                ? x.Card with { LastMessage = last.Length > 140 ? last[..140] + "…" : last }
                : x.Card
        }).ToList();

        var stages = await db.PipelineStages.AsNoTracking()
            .Where(s => s.PipelineId == pipelineId)
            .OrderBy(s => s.OrderIndex)
            .Select(s => new { s.Id, s.Name, s.OrderIndex })
            .ToListAsync(cancellationToken);

        if (stages.Count == 0)
        {
            var trackedPipeline = await db.Pipelines
                .FirstAsync(p => p.Id == pipelineId, cancellationToken);

            for (var i = 0; i < DefaultStageNames.Length; i++)
            {
                trackedPipeline.AddStage(DefaultStageNames[i], i);
            }

            await db.SaveChangesAsync(cancellationToken);

            stages = await db.PipelineStages.AsNoTracking()
                .Where(s => s.PipelineId == pipelineId)
                .OrderBy(s => s.OrderIndex)
                .Select(s => new { s.Id, s.Name, s.OrderIndex })
                .ToListAsync(cancellationToken);
        }

        var stageDtos = stages.Select(stage => new PipelineBoardStageDto(
            stage.Id,
            stage.Name,
            stage.OrderIndex,
            cards.Where(x => x.PipelineStageId == stage.Id)
                .Select(x => x.Card)
                .OrderByDescending(x => x.UpdatedAtUtc ?? x.CreatedAtUtc)
                .ToList()))
            .ToList();

        return OperationResult<PipelineBoardDto>.Success(
            new PipelineBoardDto(pipeline.Id, pipeline.Name, pipeline.IsActive, stageDtos));
    }
}
