using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Automation.DTOs;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Automation.Commands.CreateAutomationRule;

public record CreateAutomationRuleCommand(
    string Name,
    string TriggerEvent,
    AutomationActionType ActionType,
    string ActionConfigJson,
    string? ConditionJson = null) : IRequest<OperationResult<AutomationRuleDto>>;

public class CreateAutomationRuleCommandHandler(IApplicationDbContext context)
    : IRequestHandler<CreateAutomationRuleCommand, OperationResult<AutomationRuleDto>>
{
    public async Task<OperationResult<AutomationRuleDto>> Handle(
        CreateAutomationRuleCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return OperationResult<AutomationRuleDto>.Failure(OperationError.Validation("Name is required."));
        }

        if (string.IsNullOrWhiteSpace(request.TriggerEvent))
        {
            return OperationResult<AutomationRuleDto>.Failure(OperationError.Validation("TriggerEvent is required."));
        }

        if (string.IsNullOrWhiteSpace(request.ActionConfigJson))
        {
            return OperationResult<AutomationRuleDto>.Failure(OperationError.Validation("ActionConfigJson is required."));
        }

        var rule = new AutomationRule(
            request.Name,
            request.TriggerEvent,
            request.ActionType,
            request.ActionConfigJson,
            request.ConditionJson);

        context.AutomationRules.Add(rule);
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
