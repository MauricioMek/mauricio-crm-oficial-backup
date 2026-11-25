using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Integrations.DTOs;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;

namespace M2K.Application.Features.Integrations.Commands.CreateIntegrationConnection;

public record CreateIntegrationConnectionCommand(
    string Name,
    IntegrationProvider Provider,
    string? BaseUrl = null,
    string? ApiKeyOrSecret = null,
    string? ConfigJson = null) : IRequest<OperationResult<IntegrationConnectionDto>>;

public class CreateIntegrationConnectionCommandHandler(IApplicationDbContext context)
    : IRequestHandler<CreateIntegrationConnectionCommand, OperationResult<IntegrationConnectionDto>>
{
    public async Task<OperationResult<IntegrationConnectionDto>> Handle(
        CreateIntegrationConnectionCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return OperationResult<IntegrationConnectionDto>.Failure(
                OperationError.Validation("Name is required."));
        }

        var connection = new IntegrationConnection(
            request.Name,
            request.Provider,
            request.BaseUrl,
            request.ApiKeyOrSecret,
            request.ConfigJson);

        context.IntegrationConnections.Add(connection);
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
