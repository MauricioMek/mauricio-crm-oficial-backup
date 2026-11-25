using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Automation.Commands.DeleteAutomationRule;

public record DeleteAutomationRuleCommand(Guid Id) : IRequest<OperationResult<bool>>;

public class DeleteAutomationRuleCommandHandler(IApplicationDbContext context)
    : IRequestHandler<DeleteAutomationRuleCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(
        DeleteAutomationRuleCommand request,
        CancellationToken cancellationToken)
    {
        var rule = await context.AutomationRules
            .FirstOrDefaultAsync(r => r.Id == request.Id, cancellationToken);

        if (rule == null)
        {
            return OperationResult<bool>.Failure(
                OperationError.NotFound($"Automation rule '{request.Id}' was not found."));
        }

        context.AutomationRules.Remove(rule);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
