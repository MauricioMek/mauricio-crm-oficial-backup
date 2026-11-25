using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Integrations.DTOs;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Integrations.Commands.ProcessPublicWebhook;

public record ProcessPublicWebhookCommand(
    string Token,
    string? EventType,
    JsonElement Payload) : IRequest<OperationResult<WebhookProcessingResultDto>>;

public class ProcessPublicWebhookCommandHandler(IApplicationDbContext context)
    : IRequestHandler<ProcessPublicWebhookCommand, OperationResult<WebhookProcessingResultDto>>
{
    public async Task<OperationResult<WebhookProcessingResultDto>> Handle(
        ProcessPublicWebhookCommand request,
        CancellationToken cancellationToken)
    {
        var token = request.Token.Trim();
        var connection = await context.IntegrationConnections
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(c => c.WebhookToken == token, cancellationToken);

        if (connection == null)
        {
            return OperationResult<WebhookProcessingResultDto>.Failure(
                OperationError.NotFound("Integration connection for this webhook token was not found."));
        }

        if (connection.Status != IntegrationStatus.Active)
        {
            return OperationResult<WebhookProcessingResultDto>.Failure(
                OperationError.Validation("Integration connection is currently inactive."));
        }

        var eventType = string.IsNullOrWhiteSpace(request.EventType) ? "generic.webhook" : request.EventType.Trim();
        var payloadJson = request.Payload.ValueKind == JsonValueKind.Undefined
            ? "{}"
            : request.Payload.GetRawText();

        var log = new WebhookEventLog(connection.Id, eventType, payloadJson)
        {
            TenantId = connection.TenantId
        };

        // If the payload has lead-like fields, auto-ingest a lead for convenience
        try
        {
            if (request.Payload.ValueKind == JsonValueKind.Object)
            {
                var name = TryGetStringProperty(request.Payload, "name", "nome", "fullName", "contact_name");
                var email = TryGetStringProperty(request.Payload, "email", "mail", "contact_email");
                var phone = TryGetStringProperty(request.Payload, "phone", "telefone", "whatsapp", "mobile");
                var company = TryGetStringProperty(request.Payload, "company", "empresa", "organization");

                if (!string.IsNullOrWhiteSpace(name))
                {
                    var lead = new Lead(name, email, phone, company)
                    {
                        TenantId = connection.TenantId
                    };
                    context.Leads.Add(lead);
                }
            }

            log.MarkProcessed();
            connection.RecordSyncSuccess();
        }
        catch (Exception ex)
        {
            log.MarkFailed(ex.Message);
            connection.RecordSyncFailure(ex.Message);
        }

        context.WebhookEventLogs.Add(log);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<WebhookProcessingResultDto>.Success(
            new WebhookProcessingResultDto(true, "Webhook processed successfully.", log.Id));
    }

    private static string? TryGetStringProperty(JsonElement element, params string[] propertyNames)
    {
        foreach (var prop in propertyNames)
        {
            if (element.TryGetProperty(prop, out var val) && val.ValueKind == JsonValueKind.String)
            {
                var str = val.GetString();
                if (!string.IsNullOrWhiteSpace(str))
                {
                    return str.Trim();
                }
            }
        }
        return null;
    }
}
