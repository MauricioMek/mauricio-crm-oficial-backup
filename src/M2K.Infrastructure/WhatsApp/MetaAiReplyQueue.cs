using System.Threading.Channels;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace M2K.Infrastructure.WhatsApp;

/// <summary>
/// Accepts a Meta inbound, dispatches to external automation (n8n) and runs the assistant reply in background
/// after the webhook has returned 200.
/// A new scope is opened per message so the request's DbContext is never reused.
/// </summary>
public sealed class MetaAiReplyQueue(IServiceScopeFactory scopes, ILogger<MetaAiReplyQueue> logger)
    : BackgroundService, IMetaAiIngress
{
    private readonly Channel<WhatsAppInboundEvent> channel = Channel.CreateBounded<WhatsAppInboundEvent>(new BoundedChannelOptions(200)
    {
        FullMode = BoundedChannelFullMode.DropWrite,
        SingleReader = true
    });

    public async Task OnInboundAsync(WhatsAppInboundEvent inboundEvent, CancellationToken cancellationToken = default)
    {
        // 1. Despacha evento normalizado para automação externa (n8n) se configurada (não bloqueante)
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var automation = scope.ServiceProvider.GetService<IExternalAutomationClient>();
            if (automation is not null)
            {
                await automation.PublishEventAsync("whatsapp.message.received", inboundEvent, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to publish WhatsApp inbound event to external automation for tenant {TenantId}.", inboundEvent.TenantId);
        }

        // 2. Enfileira para processamento assíncrono interno da IA
        if (!channel.Writer.TryWrite(inboundEvent))
            logger.LogWarning("Meta AI queue is full; the reply for tenant {TenantId} was not queued.", inboundEvent.TenantId);
    }

    public Task OnInboundAsync(Guid tenantId, string phone, string? text, CancellationToken cancellationToken = default) =>
        OnInboundAsync(new WhatsAppInboundEvent(
            tenantId,
            "meta",
            null,
            null,
            "",
            phone,
            "text",
            text ?? "",
            DateTimeOffset.UtcNow,
            Guid.NewGuid().ToString("N")), cancellationToken);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var item in channel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<ISender>()
                    .Send(new DispatchWhatsAppAiReplyCommand(
                        item.TenantId,
                        item.Phone,
                        item.MessageContent,
                        item.Provider,
                        item.MessageId,
                        item.CorrelationId), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Meta AI reply failed for tenant {TenantId}.", item.TenantId);
            }
        }
    }
}
