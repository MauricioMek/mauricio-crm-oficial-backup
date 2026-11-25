using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Messaging;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Webhooks.WhatsApp;

/// <summary>Contrato interno normalizado para eventos de mensagens recebidas via WhatsApp.</summary>
public sealed record WhatsAppInboundEvent(
    Guid TenantId,
    string Provider,
    string? MessageId,
    Guid? ContactId,
    string PhoneNumberId,
    string? FromPhone,
    string MessageType,
    string MessageContent,
    DateTimeOffset Timestamp,
    string CorrelationId)
{
    public string Phone => FromPhone ?? PhoneNumberId;
}

/// <summary>Called after a Meta inbound message is stored. Failures must not fail the webhook.</summary>
public interface IMetaAiIngress
{
    /// <summary>Queues the reply. Must return before the AI call so the webhook can answer 200.</summary>
    Task OnInboundAsync(WhatsAppInboundEvent inboundEvent, CancellationToken cancellationToken = default);

    /// <summary>Overload for legacy or direct calls.</summary>
    Task OnInboundAsync(Guid tenantId, string phone, string? text, CancellationToken cancellationToken = default) =>
        OnInboundAsync(new WhatsAppInboundEvent(tenantId, "meta", null, null, phone, null, "text", text ?? "", DateTimeOffset.UtcNow, Guid.NewGuid().ToString("N")), cancellationToken);
}

/// <summary>
/// Builds the same assistant context n8n uses, then sends the reply through the tenant's channel.
/// Evolution stays on its current automation. Meta goes through <see cref="IMetaWhatsAppService"/>,
/// which no-ops the Graph call while simulation mode is on.
/// </summary>
public sealed record DispatchWhatsAppAiReplyCommand(
    Guid TenantId,
    string Phone,
    string? Text,
    string Provider = "meta",
    string? MessageId = null,
    string? CorrelationId = null)
    : IRequest<OperationResult>;

public sealed class DispatchWhatsAppAiReplyCommandHandler(
    IApplicationDbContext db,
    ISender mediator,
    ICrmAiService ai,
    IMetaWhatsAppService meta)
    : IRequestHandler<DispatchWhatsAppAiReplyCommand, OperationResult>
{
    public async Task<OperationResult> Handle(DispatchWhatsAppAiReplyCommand request, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == request.TenantId && t.IsActive)
            .Select(t => new { t.WhatsappChannel })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
            return OperationResult.Failure(OperationError.NotFound("Empresa não encontrada."));
        // Evolution replies are still produced by the n8n workflow. This path only closes the Meta loop.
        if (tenant.WhatsappChannel != MessagingChannels.Meta)
            return OperationResult.Success();

        var context = await mediator.Send(
            new GetWhatsAppAssistantContextQuery(request.TenantId, request.Phone, Message: request.Text), cancellationToken);
        if (!context.IsSuccess || context.Value is null)
            return OperationResult.Success();

        var ctx = context.Value;
        string? reply = ctx.CannedReply;
        if (reply is null && ctx.ReplyAllowed)
        {
            try
            {
                var suggested = await ai.SuggestReplyAsync(request.Text ?? "", ctx.SystemPrompt, cancellationToken);
                reply = string.IsNullOrWhiteSpace(suggested.SuggestedReply) ? ctx.FallbackMessage : suggested.SuggestedReply;
            }
            catch (Exception)
            {
                reply = ctx.FallbackMessage;
            }
        }
        if (string.IsNullOrWhiteSpace(reply))
            return OperationResult.Success();

        var sent = await meta.SendTextAsync(request.TenantId, request.Phone, reply, cancellationToken);
        if (!sent.IsSuccess || sent.Value is null)
            return OperationResult.Success();

        // In simulation mode, MetaWhatsAppService already saved the message with MarkSimulated().
        if (!sent.Value.Simulated)
        {
            var message = new CommunicationMessage(
                CommunicationChannel.WhatsApp, MessageDirection.Outbound,
                "whatsapp-business", WhatsAppPhone.Normalize(request.Phone) ?? request.Phone, reply.Trim(),
                sent.Value.MessageId)
            { TenantId = request.TenantId };
            message.MarkSent();
            db.CommunicationMessages.Add(message);
            await db.SaveChangesAsync(cancellationToken);
        }
        return OperationResult.Success();
    }
}
