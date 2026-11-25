using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Integrations.DTOs;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Integrations.Queries.GetIntegrationConnections;

public record GetIntegrationConnectionsQuery : IRequest<OperationResult<List<IntegrationConnectionDto>>>;

public class GetIntegrationConnectionsQueryHandler(IApplicationDbContext context)
    : IRequestHandler<GetIntegrationConnectionsQuery, OperationResult<List<IntegrationConnectionDto>>>
{
    public async Task<OperationResult<List<IntegrationConnectionDto>>> Handle(
        GetIntegrationConnectionsQuery request,
        CancellationToken cancellationToken)
    {
        var connections = await context.IntegrationConnections
            .OrderBy(c => c.Name)
            .Select(c => new IntegrationConnectionDto(
                c.Id,
                c.Name,
                c.Provider,
                c.WebhookToken,
                c.BaseUrl,
                c.ConfigJson,
                c.Status,
                c.LastSyncAtUtc,
                c.LastErrorMessage,
                c.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return OperationResult<List<IntegrationConnectionDto>>.Success(connections);
    }
}
