using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Integrations.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Integrations.Queries.GetIntegrationConnectionById;

public record GetIntegrationConnectionByIdQuery(Guid Id) : IRequest<OperationResult<IntegrationConnectionDto>>;

public class GetIntegrationConnectionByIdQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetIntegrationConnectionByIdQuery, OperationResult<IntegrationConnectionDto>>
{
    public async Task<OperationResult<IntegrationConnectionDto>> Handle(
        GetIntegrationConnectionByIdQuery request,
        CancellationToken cancellationToken)
    {
        var connection = await context.IntegrationConnections
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (connection == null)
        {
            return OperationResult<IntegrationConnectionDto>.Failure(
                OperationError.NotFound($"Integration connection '{request.Id}' was not found."));
        }

        var dto = new IntegrationConnectionDto(
            connection.Id,
            connection.Name,
            connection.Provider,
            connection.WebhookToken,
            connection.BaseUrl,
            connection.ConfigJson,
            connection.Status,
            connection.LastSyncAtUtc,
            connection.LastErrorMessage,
            connection.CreatedAtUtc);

        return OperationResult<IntegrationConnectionDto>.Success(dto);
    }
}
