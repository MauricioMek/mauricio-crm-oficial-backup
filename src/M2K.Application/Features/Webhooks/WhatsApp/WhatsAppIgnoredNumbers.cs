using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Webhooks.WhatsApp;

/// <summary>
/// Numbers (customers, staff, personal contacts) that must never get an automatic AI reply.
/// Stored on the tenant as comma-separated national numbers; compared by DDD + last 8 digits.
/// </summary>
public static class WhatsAppIgnoredNumbers
{
    public const int MaxNumbers = 200;

    /// <summary>Splits free text ("11999998888, 11 98888-7777\n...") into valid national numbers and rejected entries.</summary>
    public static (List<string> Valid, List<string> Invalid) Parse(string? raw)
    {
        var valid = new List<string>();
        var invalid = new List<string>();
        var seen = new HashSet<string>();
        var entries = (raw ?? string.Empty).Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var entry in entries)
        {
            var national = WhatsAppPhone.Normalize(entry);
            if (national is null) { invalid.Add(entry); continue; }
            if (seen.Add(WhatsAppPhone.MatchKey(national)!)) valid.Add(national);
        }
        return (valid, invalid);
    }

    public const int MaxTestNumbers = 10;

    public static bool ShouldSilence(bool aiEnabled, string? stored, string? phone) =>
        !aiEnabled || Contains(stored, phone);

    /// <summary>
    /// Same rule plus the homologation mode: while it is on, only the authorized test numbers may get an AI reply,
    /// everybody else (customers, suppliers, groups) is silenced. The silent list still wins over the test list.
    /// </summary>
    public static bool ShouldSilence(bool aiEnabled, string? stored, string? phone, bool testMode, string? testNumbers) =>
        ShouldSilence(aiEnabled, stored, phone) || (testMode && !Contains(testNumbers, phone));

    public static bool Contains(string? stored, string? phone)
    {
        var key = WhatsAppPhone.MatchKey(phone);
        if (key is null || string.IsNullOrWhiteSpace(stored)) return false;
        return Parse(stored).Valid.Any(n => WhatsAppPhone.MatchKey(n) == key);
    }

    public static string Serialize(IEnumerable<string> numbers) => string.Join(",", numbers);

    public static List<string> ToList(string? stored) => Parse(stored).Valid;
}

public static class WhatsAppTenantResolver
{
    public static async Task<Guid?> ResolveAsync(IApplicationDbContext db, Guid tenantId, string? instance, CancellationToken cancellationToken)
    {
        if (tenantId != Guid.Empty)
        {
            var known = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(t => t.Id == tenantId && t.IsActive, cancellationToken);
            return known ? tenantId : null;
        }

        var slug = WhatsAppInstanceNames.SlugFrom(instance);
        if (slug is null) return null;
        return await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.IsActive && t.Slug == slug)
            .Select(t => (Guid?)t.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }
}

/// <summary>Asked by n8n before it calls the AI: is this sender on the tenant's silent list?</summary>
public record CheckWhatsAppIgnoredQuery(Guid TenantId, string Phone, string? Instance = null)
    : IRequest<OperationResult<bool>>;

public class CheckWhatsAppIgnoredQueryHandler(IApplicationDbContext db)
    : IRequestHandler<CheckWhatsAppIgnoredQuery, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(CheckWhatsAppIgnoredQuery request, CancellationToken cancellationToken)
    {
        var tenantId = await WhatsAppTenantResolver.ResolveAsync(db, request.TenantId, request.Instance, cancellationToken);
        if (tenantId is null)
            return OperationResult<bool>.Failure(OperationError.NotFound("Empresa não encontrada."));
        if (WhatsAppPhone.Normalize(request.Phone) is null)
            return OperationResult<bool>.Failure(OperationError.Validation("Telefone do WhatsApp inválido."));

        var row = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId.Value)
            .Select(t => new { t.WhatsappIgnoredNumbers, t.WhatsappAiEnabled, t.WhatsappAiTestMode, t.WhatsappAiTestNumbers })
            .FirstOrDefaultAsync(cancellationToken);
        return OperationResult<bool>.Success(
            WhatsAppIgnoredNumbers.ShouldSilence(row?.WhatsappAiEnabled ?? true, row?.WhatsappIgnoredNumbers, request.Phone,
                row?.WhatsappAiTestMode ?? false, row?.WhatsappAiTestNumbers));
    }
}

public record WhatsAppIgnoredNumbersDto(IReadOnlyList<string> Numbers);

public record GetWhatsAppIgnoredNumbersQuery : IRequest<OperationResult<WhatsAppIgnoredNumbersDto>>;

public class GetWhatsAppIgnoredNumbersQueryHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<GetWhatsAppIgnoredNumbersQuery, OperationResult<WhatsAppIgnoredNumbersDto>>
{
    public async Task<OperationResult<WhatsAppIgnoredNumbersDto>> Handle(GetWhatsAppIgnoredNumbersQuery request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppIgnoredNumbersDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));

        var stored = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => t.WhatsappIgnoredNumbers)
            .FirstOrDefaultAsync(cancellationToken);
        return OperationResult<WhatsAppIgnoredNumbersDto>.Success(new WhatsAppIgnoredNumbersDto(WhatsAppIgnoredNumbers.ToList(stored)));
    }
}

public record WhatsAppAiSettingsDto(bool Enabled);

public record GetWhatsAppAiSettingsQuery : IRequest<OperationResult<WhatsAppAiSettingsDto>>;

public class GetWhatsAppAiSettingsQueryHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<GetWhatsAppAiSettingsQuery, OperationResult<WhatsAppAiSettingsDto>>
{
    public async Task<OperationResult<WhatsAppAiSettingsDto>> Handle(GetWhatsAppAiSettingsQuery request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppAiSettingsDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));
        var enabled = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => (bool?)t.WhatsappAiEnabled)
            .FirstOrDefaultAsync(cancellationToken);
        return enabled is null
            ? OperationResult<WhatsAppAiSettingsDto>.Failure(OperationError.NotFound("Empresa não encontrada."))
            : OperationResult<WhatsAppAiSettingsDto>.Success(new WhatsAppAiSettingsDto(enabled.Value));
    }
}

public record SetWhatsAppAiEnabledCommand(bool Enabled) : IRequest<OperationResult<WhatsAppAiSettingsDto>>;

public class SetWhatsAppAiEnabledCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<SetWhatsAppAiEnabledCommand, OperationResult<WhatsAppAiSettingsDto>>
{
    public async Task<OperationResult<WhatsAppAiSettingsDto>> Handle(SetWhatsAppAiEnabledCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppAiSettingsDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return OperationResult<WhatsAppAiSettingsDto>.Failure(OperationError.NotFound("Empresa não encontrada."));
        tenant.WhatsappAiEnabled = request.Enabled;
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<WhatsAppAiSettingsDto>.Success(new WhatsAppAiSettingsDto(tenant.WhatsappAiEnabled));
    }
}

/// <summary>Replaces the whole list. Free text; entries are normalized and de-duplicated.</summary>
public record SetWhatsAppIgnoredNumbersCommand(string? Numbers) : IRequest<OperationResult<WhatsAppIgnoredNumbersDto>>;

public class SetWhatsAppIgnoredNumbersCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<SetWhatsAppIgnoredNumbersCommand, OperationResult<WhatsAppIgnoredNumbersDto>>
{
    public async Task<OperationResult<WhatsAppIgnoredNumbersDto>> Handle(SetWhatsAppIgnoredNumbersCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppIgnoredNumbersDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));

        var (valid, invalid) = WhatsAppIgnoredNumbers.Parse(request.Numbers);
        if (invalid.Count > 0)
        {
            return OperationResult<WhatsAppIgnoredNumbersDto>.Failure(OperationError.Validation(
                $"Número(s) inválido(s): {string.Join(", ", invalid.Take(5))}. Use DDD + número, ex: 11999998888."));
        }
        if (valid.Count > WhatsAppIgnoredNumbers.MaxNumbers)
        {
            return OperationResult<WhatsAppIgnoredNumbersDto>.Failure(OperationError.Validation(
                $"A lista aceita no máximo {WhatsAppIgnoredNumbers.MaxNumbers} números."));
        }

        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return OperationResult<WhatsAppIgnoredNumbersDto>.Failure(OperationError.NotFound("Empresa não encontrada."));

        tenant.WhatsappIgnoredNumbers = valid.Count == 0 ? null : WhatsAppIgnoredNumbers.Serialize(valid);
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<WhatsAppIgnoredNumbersDto>.Success(new WhatsAppIgnoredNumbersDto(valid));
    }
}
