using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Automation.Commands.ToggleAutomationRule;

public record ToggleAutomationRuleCommand(Guid Id, bool Enable) : IRequest<OperationResult<bool>>;

public class ToggleAutomationRuleCommandHandler(IApplicationDbContext context)
    : IRequestHandler<ToggleAutomationRuleCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(
        ToggleAutomationRuleCommand request,
        CancellationToken cancellationToken)
    {
        var rule = await context.AutomationRules
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (rule == null)
        {
            return OperationResult<bool>.Failure(
                OperationError.NotFound($"Automation rule '{request.Id}' was not found."));
        }

        if (request.Enable)
        {
            rule.Enable();
        }
        else
        {
            rule.Disable();
        }

        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(rule.IsEnabled);
    }
}
