using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Integrations.Commands.RegenerateWebhookToken;

public record RegenerateWebhookTokenCommand(Guid Id) : IRequest<OperationResult<string>>;

public class RegenerateWebhookTokenCommandHandler(IApplicationDbContext context)
    : IRequestHandler<RegenerateWebhookTokenCommand, OperationResult<string>>
{
    public async Task<OperationResult<string>> Handle(
        RegenerateWebhookTokenCommand request,
        CancellationToken cancellationToken)
    {
        var connection = await context.IntegrationConnections
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (connection == null)
        {
            return OperationResult<string>.Failure(
                OperationError.NotFound($"Integration connection '{request.Id}' was not found."));
        }

        connection.RegenerateWebhookToken();
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<string>.Success(connection.WebhookToken);
    }
}
