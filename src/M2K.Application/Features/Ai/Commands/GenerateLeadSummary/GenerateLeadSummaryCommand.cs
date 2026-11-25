using System.Diagnostics;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Ai.DTOs;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Ai.Commands.GenerateLeadSummary;

public record GenerateLeadSummaryCommand(Guid LeadId) : IRequest<OperationResult<LeadSummaryResultDto>>;

public class GenerateLeadSummaryCommandHandler(
    IApplicationDbContext context,
    ICrmAiService aiService) : IRequestHandler<GenerateLeadSummaryCommand, OperationResult<LeadSummaryResultDto>>
{
    public async Task<OperationResult<LeadSummaryResultDto>> Handle(
        GenerateLeadSummaryCommand request,
        CancellationToken cancellationToken)
    {
        var lead = await context.Leads
            .FirstOrDefaultAsync(l => l.Id == request.LeadId, cancellationToken);

        if (lead == null)
        {
            return OperationResult<LeadSummaryResultDto>.Failure(
                OperationError.NotFound($"Lead '{request.LeadId}' was not found."));
        }

        var activities = await context.Activities
            .Where(a => a.LeadId == request.LeadId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(5)
            .ToListAsync(cancellationToken);

        var sw = Stopwatch.StartNew();
        var result = await aiService.SummarizeLeadAsync(lead, activities, cancellationToken);
        sw.Stop();

        var prompt = $"Summarize lead {lead.Name} ({lead.CompanyName}) with {activities.Count} activities.";
        var log = new AiInteractionLog(
            "lead_summary",
            prompt,
            result.Summary,
            result.TokensUsed,
            sw.ElapsedMilliseconds,
            leadId: lead.Id);

        context.AiInteractionLogs.Add(log);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<LeadSummaryResultDto>.Success(result);
    }
}
