using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Automation.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Automation.Queries.GetAutomationRules;

public record GetAutomationRulesQuery(string? TriggerEvent = null) : IRequest<OperationResult<List<AutomationRuleDto>>>;

public class GetAutomationRulesQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetAutomationRulesQuery, OperationResult<List<AutomationRuleDto>>>
{
    public async Task<OperationResult<List<AutomationRuleDto>>> Handle(
        GetAutomationRulesQuery request,
        CancellationToken cancellationToken)
    {
        var query = context.AutomationRules.AsQueryable();

        if (!string.IsNullOrWhiteSpace(request.TriggerEvent))
        {
            query = query.Where(r => r.TriggerEvent == request.TriggerEvent.Trim());
        }

        var rules = await query
            .OrderBy(r => r.Name)
            .Select(r => new AutomationRuleDto(
                r.Id,
                r.Name,
                r.TriggerEvent,
                r.ConditionJson,
                r.ActionType,
                r.ActionConfigJson,
                r.IsEnabled,
                r.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<List<AutomationRuleDto>>.Success(rules);
    }
}
