using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Integrations.Commands.DeleteIntegrationConnection;

public record DeleteIntegrationConnectionCommand(Guid Id) : IRequest<OperationResult<bool>>;

public class DeleteIntegrationConnectionCommandHandler(IApplicationDbContext context)
    : IRequestHandler<DeleteIntegrationConnectionCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(
        DeleteIntegrationConnectionCommand request,
        CancellationToken cancellationToken)
    {
        var connection = await context.IntegrationConnections
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (connection == null)
        {
            return OperationResult<bool>.Failure(
                OperationError.NotFound($"Integration connection '{request.Id}' was not found."));
        }

        context.IntegrationConnections.Remove(connection);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<bool>.Success(true);
    }
}
