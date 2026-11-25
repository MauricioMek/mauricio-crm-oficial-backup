using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Integrations.DTOs;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Integrations.Commands.UpdateIntegrationConnection;

public record UpdateIntegrationConnectionCommand(
    Guid Id,
    string Name,
    string? BaseUrl = null,
    string? ApiKeyOrSecret = null,
    string? ConfigJson = null,
    IntegrationStatus? Status = null) : IRequest<OperationResult<IntegrationConnectionDto>>;

public class UpdateIntegrationConnectionCommandHandler(IApplicationDbContext context)
    : IRequestHandler<UpdateIntegrationConnectionCommand, OperationResult<IntegrationConnectionDto>>
{
    public async Task<OperationResult<IntegrationConnectionDto>> Handle(
        UpdateIntegrationConnectionCommand request,
        CancellationToken cancellationToken)
    {
        var connection = await context.IntegrationConnections
            .FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);

        if (connection == null)
        {
            return OperationResult<IntegrationConnectionDto>.Failure(
                OperationError.NotFound($"Integration connection '{request.Id}' was not found."));
        }

        connection.Update(request.Name, request.BaseUrl, request.ApiKeyOrSecret, request.ConfigJson);

        if (request.Status.HasValue)
        {
            if (request.Status.Value == IntegrationStatus.Active)
            {
                connection.Activate();
            }
            else if (request.Status.Value == IntegrationStatus.Inactive)
            {
                connection.Deactivate();
            }
        }

        await context.SaveChangesAsync(cancellationToken);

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
