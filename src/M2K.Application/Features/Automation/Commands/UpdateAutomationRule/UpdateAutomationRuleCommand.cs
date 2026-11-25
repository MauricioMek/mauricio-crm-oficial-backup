using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Automation.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Automation.Commands.UpdateAutomationRule;

public record UpdateAutomationRuleCommand(
    Guid Id,
    string Name,
    string TriggerEvent,
    AutomationActionType ActionType,
    string ActionConfigJson,
    string? ConditionJson = null,
    bool? IsEnabled = null) : IRequest<OperationResult<AutomationRuleDto>>;

public class UpdateAutomationRuleCommandHandler(IApplicationDbContext context)
    : IRequestHandler<UpdateAutomationRuleCommand, OperationResult<AutomationRuleDto>>
{
    public async Task<OperationResult<AutomationRuleDto>> Handle(
        UpdateAutomationRuleCommand request,
        CancellationToken cancellationToken)
    {
        var rule = await context.AutomationRules
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (rule == null)
        {
            return OperationResult<AutomationRuleDto>.Failure(
                OperationError.NotFound($"Automation rule '{request.Id}' was not found."));
        }

        rule.Update(
            request.Name,
            request.TriggerEvent,
            request.ActionType,
            request.ActionConfigJson,
            request.ConditionJson);

        if (request.IsEnabled.HasValue)
        {
            if (request.IsEnabled.Value)
            {
                rule.Enable();
            }
            else
            {
                rule.Disable();
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        var dto = new AutomationRuleDto(
            rule.Id,
            rule.Name,
            rule.TriggerEvent,
            rule.ConditionJson,
            rule.ActionType,
            rule.ActionConfigJson,
            rule.IsEnabled,
            rule.CreatedAtUtc);

        return OperationResult<AutomationRuleDto>.Success(dto);
    }
}
