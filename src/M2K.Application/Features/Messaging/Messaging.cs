using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Messaging;

public sealed record MetaSendResult(
    string? MessageId,
    bool Mocked,
    bool Simulated = false,
    DateTimeOffset? SimulatedAtUtc = null,
    Guid? TenantId = null,
    string? SimulatedResponse = null);

/// <summary>Sends a WhatsApp text through the official Meta Graph API for tenants whose active channel is Meta.</summary>
public interface IMetaWhatsAppService
{
    Task<OperationResult<MetaSendResult>> SendTextAsync(Guid tenantId, string toPhone, string text, CancellationToken cancellationToken = default);
}

public sealed record FxQuote(decimal Bid, decimal Ask, DateTimeOffset QuotedAt, string Source);

/// <summary>Live USD/BRL quote, on demand only (never polled).</summary>
public interface IFxRateService
{
    Task<OperationResult<FxQuote>> GetUsdBrlAsync(CancellationToken cancellationToken = default);
}

public static class MessagingChannels
{
    public const string Evolution = "evolution";
    public const string Meta = "meta";
    public static bool IsValid(string? channel) => channel is Evolution or Meta;
}

public sealed record TenantMessagingDto(
    Guid TenantId,
    string Channel,
    string? MetaPhoneNumberId,
    int Tier1Limit,
    decimal Tier1Rate,
    decimal Tier2Rate,
    string Period,
    MessageQuotaResult Usage,
    bool AllowOverquota = true);

/// <summary>Counts one outbound Meta message in the tenant's current month.</summary>
public static class MessageUsageRecorder
{
    public static async Task<int> CurrentCountAsync(IApplicationDbContext db, Guid tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var period = MessageQuota.PeriodOf(now);
        return await db.TenantMessageUsages.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.TenantId == tenantId && u.Period == period)
            .Select(u => u.MessageCount)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public static async Task RecordAsync(IApplicationDbContext db, Guid tenantId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var period = MessageQuota.PeriodOf(now);
        var row = await db.TenantMessageUsages.IgnoreQueryFilters()
            .FirstOrDefaultAsync(u => u.TenantId == tenantId && u.Period == period, cancellationToken);
        if (row is null)
        {
            row = new TenantMessageUsage(tenantId, period);
            db.TenantMessageUsages.Add(row);
        }
        row.Add();
        await db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record GetTenantMessagingQuery(Guid TenantId) : IRequest<OperationResult<TenantMessagingDto>>;

public sealed class GetTenantMessagingQueryHandler(IApplicationDbContext db)
    : IRequestHandler<GetTenantMessagingQuery, OperationResult<TenantMessagingDto>>
{
    public async Task<OperationResult<TenantMessagingDto>> Handle(GetTenantMessagingQuery request, CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == request.TenantId, cancellationToken);
        if (tenant is null)
            return OperationResult<TenantMessagingDto>.Failure(OperationError.NotFound("Tenant não encontrado."));

        var period = MessageQuota.PeriodOf(DateTimeOffset.UtcNow);
        var used = await db.TenantMessageUsages.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.TenantId == tenant.Id && u.Period == period)
            .Select(u => u.MessageCount)
            .FirstOrDefaultAsync(cancellationToken);
        return OperationResult<TenantMessagingDto>.Success(Map(tenant, period, used));
    }

    internal static TenantMessagingDto Map(Tenant tenant, string period, int used) => new(
        tenant.Id, tenant.WhatsappChannel, tenant.MetaPhoneNumberId,
        tenant.MessageTier1Limit, tenant.MessageTier1Rate, tenant.MessageTier2Rate, period,
        MessageQuota.Calculate(used, tenant.MessageTier1Limit, tenant.MessageTier1Rate, tenant.MessageTier2Rate),
        tenant.AllowOverquota);
}

public sealed record UpdateTenantMessagingCommand(
    Guid TenantId,
    string Channel,
    string? MetaPhoneNumberId,
    int Tier1Limit,
    decimal Tier1Rate,
    decimal Tier2Rate,
    bool AllowOverquota = true) : IRequest<OperationResult<TenantMessagingDto>>;

public sealed class UpdateTenantMessagingCommandHandler(IApplicationDbContext db)
    : IRequestHandler<UpdateTenantMessagingCommand, OperationResult<TenantMessagingDto>>
{
    public async Task<OperationResult<TenantMessagingDto>> Handle(UpdateTenantMessagingCommand request, CancellationToken cancellationToken)
    {
        var channel = (request.Channel ?? string.Empty).Trim().ToLowerInvariant();
        if (!MessagingChannels.IsValid(channel))
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("O canal deve ser evolution ou meta."));
        if (request.Tier1Limit is < 0 or > 10_000_000)
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("O limite da faixa 1 deve ficar entre 0 e 10.000.000."));
        if (request.Tier1Rate is < 0 or > 1000 || request.Tier2Rate is < 0 or > 1000)
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("As tarifas devem ficar entre R$ 0,00 e R$ 1.000,00 por mensagem."));
        if (request.Tier2Rate < request.Tier1Rate)
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("A tarifa da faixa 2 não pode ser menor que a da faixa 1."));

        var phoneNumberId = string.IsNullOrWhiteSpace(request.MetaPhoneNumberId) ? null : request.MetaPhoneNumberId.Trim();
        if (phoneNumberId is not null && (phoneNumberId.Length > 40 || !phoneNumberId.All(char.IsAsciiDigit)))
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("O Phone Number ID da Meta tem só dígitos (até 40)."));
        if (channel == MessagingChannels.Meta && phoneNumberId is null)
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("Informe o Phone Number ID para usar o canal Meta."));

        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == request.TenantId, cancellationToken);
        if (tenant is null)
            return OperationResult<TenantMessagingDto>.Failure(OperationError.NotFound("Tenant não encontrado."));
        if (phoneNumberId is not null
            && await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Id != tenant.Id && t.MetaPhoneNumberId == phoneNumberId, cancellationToken))
            return OperationResult<TenantMessagingDto>.Failure(OperationError.Validation("Esse Phone Number ID já pertence a outra empresa."));

        tenant.WhatsappChannel = channel;
        tenant.MetaPhoneNumberId = phoneNumberId;
        tenant.MessageTier1Limit = request.Tier1Limit;
        tenant.MessageTier1Rate = decimal.Round(request.Tier1Rate, 4);
        tenant.MessageTier2Rate = decimal.Round(request.Tier2Rate, 4);
        tenant.AllowOverquota = request.AllowOverquota;
        await db.SaveChangesAsync(cancellationToken);

        var period = MessageQuota.PeriodOf(DateTimeOffset.UtcNow);
        var used = await db.TenantMessageUsages.IgnoreQueryFilters().AsNoTracking()
            .Where(u => u.TenantId == tenant.Id && u.Period == period)
            .Select(u => u.MessageCount)
            .FirstOrDefaultAsync(cancellationToken);
        return OperationResult<TenantMessagingDto>.Success(GetTenantMessagingQueryHandler.Map(tenant, period, used));
    }
}

public sealed record GetUsdBrlQuoteQuery : IRequest<OperationResult<FxQuote>>;

public sealed class GetUsdBrlQuoteQueryHandler(IFxRateService fx) : IRequestHandler<GetUsdBrlQuoteQuery, OperationResult<FxQuote>>
{
    public Task<OperationResult<FxQuote>> Handle(GetUsdBrlQuoteQuery request, CancellationToken cancellationToken) =>
        fx.GetUsdBrlAsync(cancellationToken);
}

/// <summary>The merchant (or an automation) sends a WhatsApp text through the tenant's active channel.</summary>
public sealed record SendWhatsAppTextCommand(string Phone, string Text) : IRequest<OperationResult<MetaSendResult>>;

public sealed class SendWhatsAppTextCommandHandler(ITenantContext tenantContext, IApplicationDbContext db, IMetaWhatsAppService meta)
    : IRequestHandler<SendWhatsAppTextCommand, OperationResult<MetaSendResult>>
{
    public async Task<OperationResult<MetaSendResult>> Handle(SendWhatsAppTextCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<MetaSendResult>.Failure(OperationError.Unauthorized("Nenhuma empresa ativa."));
        if (string.IsNullOrWhiteSpace(request.Text) || request.Text.Length > 4096)
            return OperationResult<MetaSendResult>.Failure(OperationError.Validation("A mensagem deve ter entre 1 e 4096 caracteres."));

        var channel = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId).Select(t => t.WhatsappChannel).FirstOrDefaultAsync(cancellationToken);
        if (channel != MessagingChannels.Meta)
            return OperationResult<MetaSendResult>.Failure(OperationError.Validation("O canal ativo desta empresa é o QR code (n8n): o envio sai pelo fluxo de automação."));

        return await meta.SendTextAsync(tenantId, request.Phone, request.Text.Trim(), cancellationToken);
    }
}
