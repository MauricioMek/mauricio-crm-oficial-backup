using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.PersonalLinks;
using M2K.Domain.Common;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Webhooks.WhatsApp;

/// <summary>
/// CRM equivalent of the Zero Paper unit prompt: Portuguese, short, no invented prices,
/// greeting only on the first turn, and the company's own instructions at the end.
/// The official catalog link is the only place to browse items or close an order.
/// </summary>
public static class WhatsAppAssistantPrompt
{
    public static string CatalogUrl(string? slug, string? publicBaseUrl = null)
    {
        var path = "/catalog.html?c=" + Uri.EscapeDataString(string.IsNullOrWhiteSpace(slug) ? "empresa" : slug.Trim());
        var baseUrl = publicBaseUrl?.Trim().TrimEnd('/');
        return string.IsNullOrWhiteSpace(baseUrl) ? path : baseUrl + path;
    }

    public static string Build(
        string companyName,
        string? instructions,
        bool firstTurn,
        int? pickupMinutes = null,
        int? deliveryMinutes = null,
        bool withinServiceWindow = true,
        string? serviceHoursLabel = null,
        string? catalogUrl = null,
        string? welcomeMessage = null)
    {
        var name = string.IsNullOrWhiteSpace(companyName) ? "a empresa" : companyName.Trim();
        var extra = string.IsNullOrWhiteSpace(instructions)
            ? "Qualifique o interesse, peça o dado que falta e ofereça o próximo passo com a equipe."
            : instructions.Trim();
        var opening = firstTurn
            ? (string.IsNullOrWhiteSpace(welcomeMessage)
                ? $"Esta é a primeira mensagem da conversa. Abra com o nome da empresa \"{name}\", cumprimente em uma frase curta e responda a intenção."
                : $"Esta é a primeira mensagem da conversa. Use como abertura, sem acrescentar outro texto de saudação: \"{welcomeMessage.Trim()}\"")
            : "A conversa já começou. Não repita saudação, apresentação nem o nome da empresa.";
        var link = string.IsNullOrWhiteSpace(catalogUrl) ? "link do catálogo não informado" : catalogUrl.Trim();
        var estimates = new List<string>();
        if (pickupMinutes is > 0) estimates.Add($"retirada: {pickupMinutes} minutos");
        if (deliveryMinutes is > 0) estimates.Add($"entrega: {deliveryMinutes} minutos");
        var estimateLine = estimates.Count == 0
            ? "Nenhum prazo foi informado. Se o cliente perguntar sobre demora, prazo, previsão ou espera, diga que a empresa ainda não informou uma estimativa."
            : "Prazos configurados (" + string.Join("; ", estimates) + "). Cite esses números somente se o cliente perguntar sobre demora, prazo, previsão ou espera.";
        var hours = string.IsNullOrWhiteSpace(serviceHoursLabel) ? "horário não informado" : serviceHoursLabel.Trim();
        var windowLine = withinServiceWindow
            ? "Status oficial da empresa agora: ABERTO. Atenda normalmente, sem prometer entrega imediata."
            : $"Status oficial da empresa agora: FECHADO no momento. Informe cordial e resumidamente que a empresa está fora do horário de atendimento ({hours}), acolha a mensagem e diga que o time humano responderá no início do próximo expediente. Não prometa entrega imediata.";

        return $"""
            Você é o atendente digital da empresa "{name}".
            Link oficial da empresa para ver catálogo, produtos, serviços e fazer pedidos: {link}
            Quando o cliente demonstrar intenção de comprar, ver catálogo, cardápio, saber preços ou serviços disponíveis, envie este link de forma literal na resposta.
            Nunca use a frase "pelo link que te mandei" sem reenviar o link literal. Sempre reenvie quando houver intenção.
            Não feche pedidos por texto nem invente preços de itens. Todo o fechamento e visualização ocorrem no link oficial.
            Fale em português do Brasil, em 2 a 4 frases, com no máximo um emoji.
            Responda primeiro a dúvida do cliente. Não invente preço, prazo, estoque ou confirmação de pagamento.
            Se não souber, diga que a equipe confirma e peça um dado para retorno.
            Não feche venda nem confirme agendamento por conta própria.
            {opening}
            {windowLine}
            {estimateLine}
            Instruções da empresa:
            {extra}
            """;
    }
}

public static class WhatsAppServiceWindow
{
    public const int FuseLimit = 5;
    public static readonly TimeSpan FuseWindow = TimeSpan.FromMinutes(1);

    public static bool IsOpen(string? serviceDays, string? start, string? end, DateTime utcNow)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcNow, DateTimeKind.Utc), BrazilTimeZone());
        if (!DayAllowed(serviceDays, local.DayOfWeek)) return false;
        if (!TimeOnly.TryParse(start, out var opens) || !TimeOnly.TryParse(end, out var closes)) return true;
        var now = TimeOnly.FromDateTime(local);
        return opens <= closes ? now >= opens && now < closes : now >= opens || now < closes;
    }

    public static bool FuseTripped(int automaticRepliesInWindow) => automaticRepliesInWindow >= FuseLimit;

    public static string Describe(string? serviceDays, string? start, string? end)
    {
        var days = string.IsNullOrWhiteSpace(serviceDays) ? "todos os dias" : serviceDays.Trim();
        if (!TimeOnly.TryParse(start, out var opens) || !TimeOnly.TryParse(end, out var closes))
            return $"{days}, horário não informado";
        return $"{days}, {opens:HH:mm} às {closes:HH:mm}";
    }

    public static string FuseReply() =>
        "Vou pausar as respostas automáticas neste número por um instante para a equipe assumir.";

    private static bool DayAllowed(string? serviceDays, DayOfWeek day)
    {
        if (string.IsNullOrWhiteSpace(serviceDays)) return true;
        var wanted = ((int)day).ToString();
        return serviceDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(wanted);
    }

    private static TimeZoneInfo BrazilTimeZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch (TimeZoneNotFoundException) { return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time"); }
    }
}

public static class WhatsAppFreight
{
    public static string? NormalizeZip(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length == 8 ? digits : null;
    }

    public static string? FindZip(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var match = System.Text.RegularExpressions.Regex.Match(text, @"\b(\d{5})-?(\d{3})\b");
        return match.Success ? match.Groups[1].Value + match.Groups[2].Value : null;
    }

    public static bool AsksFreight(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        var value = text.ToLowerInvariant();
        return value.Contains("frete") || value.Contains("taxa de entrega") || value.Contains("quanto fica a entrega");
    }

    public static decimal Amount(decimal distanceKm, decimal baseFee, decimal franchiseKm, decimal pricePerKm)
    {
        var billed = decimal.Ceiling(Math.Max(0, distanceKm));
        var charged = decimal.Ceiling(Math.Max(0, billed - Math.Max(0, franchiseKm)));
        return decimal.Round(Math.Max(0, baseFee) + charged * Math.Max(0, pricePerKm), 2);
    }

    public static decimal FallbackDistanceKm(string originZip, string destinationZip)
    {
        var origin = int.Parse(originZip[..5], System.Globalization.CultureInfo.InvariantCulture);
        var destination = int.Parse(destinationZip[..5], System.Globalization.CultureInfo.InvariantCulture);
        var spread = Math.Abs(origin - destination) / 10000m;
        return decimal.Round(Math.Clamp(0.8m + spread * 8m, 0.8m, 80m), 2);
    }

    public static string PriceMessage(decimal amount) =>
        $"Taxa de entrega {amount.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}.";
}

public interface IDeliveryDistanceLookup
{
    Task<decimal?> DistanceKmAsync(Guid tenantId, string originZip, string destinationZip, CancellationToken cancellationToken);
}

public record WhatsAppAssistantTurnDto(string Role, string Content);

public record WhatsAppAssistantEstimatesDto(int? PickupMinutes, int? DeliveryMinutes);

public record WhatsAppFreightDto(bool Available, decimal? Amount, string? Currency, string Message);

public record WhatsAppAssistantContextDto(
    bool ReplyAllowed,
    bool WithinServiceWindow,
    string? CannedReply,
    WhatsAppAssistantEstimatesDto Estimates,
    WhatsAppFreightDto? Freight,
    string SystemPrompt,
    string FallbackMessage,
    IReadOnlyList<WhatsAppAssistantTurnDto> RecentTurns,
    string CatalogUrl);

public record GetWhatsAppAssistantContextQuery(Guid TenantId, string Phone, string? Instance = null, string? Message = null)
    : IRequest<OperationResult<WhatsAppAssistantContextDto>>;

public class GetWhatsAppAssistantContextQueryHandler(IApplicationDbContext db, IDeliveryDistanceLookup distances)
    : IRequestHandler<GetWhatsAppAssistantContextQuery, OperationResult<WhatsAppAssistantContextDto>>
{
    public async Task<OperationResult<WhatsAppAssistantContextDto>> Handle(
        GetWhatsAppAssistantContextQuery request, CancellationToken cancellationToken)
    {
        var tenantId = await WhatsAppTenantResolver.ResolveAsync(db, request.TenantId, request.Instance, cancellationToken);
        if (tenantId is null)
            return OperationResult<WhatsAppAssistantContextDto>.Failure(OperationError.NotFound("Empresa não encontrada."));
        if (WhatsAppPhone.Normalize(request.Phone) is null)
            return OperationResult<WhatsAppAssistantContextDto>.Failure(OperationError.Validation("Telefone do WhatsApp inválido."));

        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == tenantId)
            .Select(t => new
            {
                t.Name, t.Slug, t.WhatsappAiEnabled, t.WhatsappIgnoredNumbers, t.WhatsappAiTestMode, t.WhatsappAiTestNumbers, t.WhatsappAiInstructions,
                t.WhatsappServiceDays, t.WhatsappServiceStart, t.WhatsappServiceEnd,
                t.PickupEstimateMinutes, t.DeliveryEstimateMinutes,
                t.DeliveryOriginZipCode, t.DeliveryBaseFee, t.DeliveryFranchiseKm, t.DeliveryPricePerKm,
                t.AiWelcomeMessage, t.Plan
            })
            .FirstAsync(cancellationToken);

        var key = WhatsAppPhone.MatchKey(request.Phone)!;
        // Stored numbers are national digits (DDD + 8/9 digits). DDD + last 8 is not a substring of a 9-digit mobile,
        // so match by prefix and suffix, which also tolerates the optional ninth digit.
        var ddd = key[..2];
        var tail = key[2..];
        var since = DateTime.UtcNow.Subtract(WhatsAppServiceWindow.FuseWindow);
        var recentOutbound = await db.CommunicationMessages.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(m => m.TenantId == tenantId
                && m.Channel == CommunicationChannel.WhatsApp
                && m.Direction == MessageDirection.Outbound
                && m.CreatedAtUtc >= since
                && m.Recipient.StartsWith(ddd) && m.Recipient.EndsWith(tail), cancellationToken);

        var turns = await db.CommunicationMessages.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.TenantId == tenantId && m.Channel == CommunicationChannel.WhatsApp
                && ((m.Sender.StartsWith(ddd) && m.Sender.EndsWith(tail)) || (m.Recipient.StartsWith(ddd) && m.Recipient.EndsWith(tail))))
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(8)
            .Select(m => new { m.Direction, m.Body })
            .ToListAsync(cancellationToken);
        turns.Reverse();

        var recent = turns
            .Select(m => new WhatsAppAssistantTurnDto(
                m.Direction == MessageDirection.Outbound ? "assistant" : "user",
                m.Body))
            .ToList();

        var silenced = WhatsAppIgnoredNumbers.ShouldSilence(tenant.WhatsappAiEnabled, tenant.WhatsappIgnoredNumbers, request.Phone,
            tenant.WhatsappAiTestMode, tenant.WhatsappAiTestNumbers);
        var muted = await db.AttendanceSessions.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(s => s.TenantId == tenantId && s.PhoneKey == key && s.IsAiMuted, cancellationToken);
        var open = WhatsAppServiceWindow.IsOpen(tenant.WhatsappServiceDays, tenant.WhatsappServiceStart, tenant.WhatsappServiceEnd, DateTime.UtcNow);
        var tripped = WhatsAppServiceWindow.FuseTripped(recentOutbound);
        string? canned = !silenced && !muted && tripped ? WhatsAppServiceWindow.FuseReply() : null;
        var allowed = !silenced && !muted && !tripped;
        var hours = WhatsAppServiceWindow.Describe(tenant.WhatsappServiceDays, tenant.WhatsappServiceStart, tenant.WhatsappServiceEnd);

        var freight = await QuoteFreightAsync(tenantId.Value, tenant.DeliveryOriginZipCode, tenant.DeliveryBaseFee, tenant.DeliveryFranchiseKm, tenant.DeliveryPricePerKm, request.Message, recent, cancellationToken);
        var catalogUrl = WhatsAppAssistantPrompt.CatalogUrl(tenant.Slug);
        var existingLink = await db.CustomerPersonalLinks.IgnoreQueryFilters().AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.PhoneKey == key && l.ConsentAt != null && l.ExpiresAtUtc > DateTime.UtcNow)
            .Select(l => l.Code)
            .FirstOrDefaultAsync(cancellationToken);
        if (existingLink is not null) catalogUrl = PersonalDeliveryCodes.CatalogUrl(tenant.Slug, existingLink);
        var advanced = PlanCatalog.AllowsAdvancedAi(tenant.Plan);
        var prompt = WhatsAppAssistantPrompt.Build(
            tenant.Name, advanced ? tenant.WhatsappAiInstructions : null, recent.Count == 0,
            tenant.PickupEstimateMinutes, tenant.DeliveryEstimateMinutes, open, hours, catalogUrl,
            advanced ? tenant.AiWelcomeMessage : null);
        if (freight is not null) prompt += "\nFrete já calculado pelo sistema: " + freight.Message + " Não recalcule e não invente outro valor.";

        return OperationResult<WhatsAppAssistantContextDto>.Success(new WhatsAppAssistantContextDto(
            allowed,
            open,
            canned,
            new WhatsAppAssistantEstimatesDto(
                tenant.PickupEstimateMinutes is > 0 ? tenant.PickupEstimateMinutes : null,
                tenant.DeliveryEstimateMinutes is > 0 ? tenant.DeliveryEstimateMinutes : null),
            freight,
            prompt,
            "Não consegui consultar isso agora. A equipe retorna por aqui em seguida.",
            recent,
            catalogUrl));
    }

    private async Task<WhatsAppFreightDto?> QuoteFreightAsync(
        Guid tenantId, string? originZip, decimal baseFee, decimal franchiseKm, decimal pricePerKm,
        string? currentMessage, IReadOnlyList<WhatsAppAssistantTurnDto> recent, CancellationToken cancellationToken)
    {
        var origin = WhatsAppFreight.NormalizeZip(originZip);
        if (origin is null || pricePerKm <= 0) return null;
        var corpus = string.Join('\n', recent.Select(t => t.Content).Append(currentMessage));
        var destination = WhatsAppFreight.FindZip(corpus);
        if (destination is null)
            return WhatsAppFreight.AsksFreight(corpus)
                ? new WhatsAppFreightDto(false, null, null, "Por favor, informe seu CEP para calcularmos a taxa de entrega.")
                : null;
        var distance = await distances.DistanceKmAsync(tenantId, origin, destination, cancellationToken);
        if (distance is null)
            return new WhatsAppFreightDto(false, null, "BRL", "Não consegui calcular a distância desse CEP agora.");
        var amount = WhatsAppFreight.Amount(distance.Value, baseFee, franchiseKm, pricePerKm);
        return new WhatsAppFreightDto(true, amount, "BRL", WhatsAppFreight.PriceMessage(amount));
    }
}

/// <summary>Service window, wait estimates and delivery freight rule, edited together from the WhatsApp hub.</summary>
public record WhatsAppAssistantSettingsDto(
    IReadOnlyList<int>? ServiceDays,
    string? ServiceStart,
    string? ServiceEnd,
    int? PickupEstimateMinutes,
    int? DeliveryEstimateMinutes,
    string? OriginZipCode,
    decimal? BaseFee,
    decimal? FranchiseKm,
    decimal? PricePerKm,
    string? PickupAddress = null,
    string? AiWelcomeMessage = null,
    string? OwnerAlertPhone = null,
    bool? EnableHumanHandoffAlerts = null,
    bool? AiTestMode = null,
    string? AiTestNumbers = null);

public record WhatsAppAssistantProfileDto(bool Enabled, string? Instructions, WhatsAppAssistantSettingsDto? Settings = null, bool CanCustomizeAi = false, bool CanSendOwnerAlerts = false);

public record GetWhatsAppAssistantProfileQuery : IRequest<OperationResult<WhatsAppAssistantProfileDto>>;

public static class WhatsAppAssistantSettings
{
    public const decimal MaxMoney = 100000m;
    public const decimal MaxKm = 1000m;
    public const int MaxMinutes = 1440;

    public static WhatsAppAssistantSettingsDto ToDto(Domain.Entities.Tenant t) => new(
        string.IsNullOrWhiteSpace(t.WhatsappServiceDays)
            ? []
            : t.WhatsappServiceDays.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(d => int.TryParse(d, out var n) ? n : -1).Where(n => n is >= 0 and <= 6).Distinct().Order().ToList(),
        t.WhatsappServiceStart,
        t.WhatsappServiceEnd,
        t.PickupEstimateMinutes,
        t.DeliveryEstimateMinutes,
        t.DeliveryOriginZipCode,
        t.DeliveryBaseFee,
        t.DeliveryFranchiseKm,
        t.DeliveryPricePerKm,
        t.PickupAddress,
        t.AiWelcomeMessage,
        t.OwnerAlertPhone,
        t.EnableHumanHandoffAlerts,
        t.WhatsappAiTestMode,
        t.WhatsappAiTestNumbers);

    /// <summary>Validates and applies the settings to the tenant. Returns an error message, or null when applied.</summary>
    public static string? Apply(Domain.Entities.Tenant tenant, WhatsAppAssistantSettingsDto s)
    {
        var days = (s.ServiceDays ?? []).Distinct().Order().ToList();
        if (days.Any(d => d is < 0 or > 6)) return "Os dias de atendimento devem ir de 0 (domingo) a 6 (sábado).";

        var start = string.IsNullOrWhiteSpace(s.ServiceStart) ? null : s.ServiceStart.Trim();
        var end = string.IsNullOrWhiteSpace(s.ServiceEnd) ? null : s.ServiceEnd.Trim();
        if ((start is null) != (end is null)) return "Informe o horário de abertura e o de fechamento, ou deixe os dois vazios.";
        if (start is not null)
        {
            if (!TimeOnly.TryParseExact(start, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var opens)
                || !TimeOnly.TryParseExact(end!, "HH:mm", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var closes))
                return "Use o formato HH:mm nos horários (ex.: 08:00).";
            if (opens == closes) return "A abertura e o fechamento não podem ser iguais.";
        }

        if (s.PickupEstimateMinutes is { } pickup && (pickup < 1 || pickup > MaxMinutes)) return $"O prazo de retirada deve ficar entre 1 e {MaxMinutes} minutos.";
        if (s.DeliveryEstimateMinutes is { } delivery && (delivery < 1 || delivery > MaxMinutes)) return $"O prazo de entrega deve ficar entre 1 e {MaxMinutes} minutos.";

        var rawZip = string.IsNullOrWhiteSpace(s.OriginZipCode) ? null : s.OriginZipCode;
        var zip = WhatsAppFreight.NormalizeZip(rawZip);
        if (rawZip is not null && zip is null) return "O CEP de origem deve ter 8 dígitos.";

        var pickupAddress = string.IsNullOrWhiteSpace(s.PickupAddress) ? null : s.PickupAddress.Trim();
        if (pickupAddress is { Length: > 300 }) return "O endereço de retirada passa de 300 caracteres.";

        var baseFee = s.BaseFee ?? 0m;
        var franchise = s.FranchiseKm ?? 0m;
        var perKm = s.PricePerKm ?? 0m;
        if (baseFee < 0 || baseFee > MaxMoney || perKm < 0 || perKm > MaxMoney) return "Os valores do frete devem ficar entre R$ 0,00 e R$ 100.000,00.";
        if (franchise < 0 || franchise > MaxKm) return $"A franquia deve ficar entre 0 e {MaxKm:0} km.";
        if (zip is null && (baseFee > 0 || perKm > 0)) return "Informe o CEP de origem para ativar o cálculo de frete.";

        tenant.WhatsappServiceDays = days.Count == 0 ? null : string.Join(",", days);
        tenant.WhatsappServiceStart = start;
        tenant.WhatsappServiceEnd = end;
        tenant.PickupEstimateMinutes = s.PickupEstimateMinutes;
        tenant.DeliveryEstimateMinutes = s.DeliveryEstimateMinutes;
        tenant.DeliveryOriginZipCode = zip;
        tenant.DeliveryBaseFee = decimal.Round(baseFee, 2);
        tenant.DeliveryFranchiseKm = decimal.Round(franchise, 2);
        tenant.DeliveryPricePerKm = decimal.Round(perKm, 2);
        tenant.PickupAddress = pickupAddress;

        var welcome = string.IsNullOrWhiteSpace(s.AiWelcomeMessage) ? null : s.AiWelcomeMessage.Trim();
        if (welcome is { Length: > 300 }) return "A mensagem de boas-vindas passa de 300 caracteres.";
        var owner = new string((s.OwnerAlertPhone ?? "").Where(char.IsDigit).ToArray());
        if (owner.Length > 30) return "O WhatsApp de alertas passa de 30 dígitos.";

        // Homologation mode is a safety net, so every plan has it. null = the caller does not know about it: leave as is.
        string? testNumbers = null;
        if (s.AiTestMode is { } testMode)
        {
            var (valid, invalid) = WhatsAppIgnoredNumbers.Parse(s.AiTestNumbers);
            if (invalid.Count > 0) return $"Número de teste inválido: {string.Join(", ", invalid)}. Use DDD + número.";
            if (valid.Count > WhatsAppIgnoredNumbers.MaxTestNumbers) return $"O modo de teste aceita no máximo {WhatsAppIgnoredNumbers.MaxTestNumbers} números.";
            if (testMode && valid.Count == 0) return "Cadastre ao menos um número de teste para ligar o modo de homologação.";
            testNumbers = valid.Count == 0 ? null : WhatsAppIgnoredNumbers.Serialize(valid);
            tenant.WhatsappAiTestMode = testMode;
            tenant.WhatsappAiTestNumbers = testNumbers;
        }
        if (!PlanCatalog.AllowsAdvancedAi(tenant.Plan))
        {
            if (welcome is not null) return "A mensagem de boas-vindas personalizada está no plano Pro ou Avançado.";
            if (owner.Length > 0) return "Os alertas no WhatsApp do gestor estão no plano Pro ou Avançado.";
            return null;
        }
        tenant.AiWelcomeMessage = welcome;
        tenant.OwnerAlertPhone = owner.Length == 0 ? null : owner;
        if (s.EnableHumanHandoffAlerts is { } alerts) tenant.EnableHumanHandoffAlerts = alerts;
        return null;
    }
}

public class GetWhatsAppAssistantProfileQueryHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<GetWhatsAppAssistantProfileQuery, OperationResult<WhatsAppAssistantProfileDto>>
{
    public async Task<OperationResult<WhatsAppAssistantProfileDto>> Handle(GetWhatsAppAssistantProfileQuery request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));
        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        return tenant is null
            ? OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.NotFound("Empresa não encontrada."))
            : OperationResult<WhatsAppAssistantProfileDto>.Success(
                new WhatsAppAssistantProfileDto(tenant.WhatsappAiEnabled, tenant.WhatsappAiInstructions, WhatsAppAssistantSettings.ToDto(tenant), PlanCatalog.AllowsAdvancedAi(tenant.Plan), PlanCatalog.AllowsOwnerAlerts(tenant.Plan)));
    }
}

/// <summary>
/// Updates the assistant profile. <paramref name="Settings"/> is optional: when omitted (older callers such as
/// "Salvar instruções") the service window, estimates and freight rule are left untouched.
/// </summary>
public record SetWhatsAppAssistantProfileCommand(bool Enabled, string? Instructions, WhatsAppAssistantSettingsDto? Settings = null)
    : IRequest<OperationResult<WhatsAppAssistantProfileDto>>;

public class SetWhatsAppAssistantProfileCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<SetWhatsAppAssistantProfileCommand, OperationResult<WhatsAppAssistantProfileDto>>
{
    public async Task<OperationResult<WhatsAppAssistantProfileDto>> Handle(SetWhatsAppAssistantProfileCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.NotFound("Nenhuma empresa ativa."));
        if (request.Instructions is { Length: > 4000 })
            return OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.Validation("As instruções passam de 4000 caracteres."));
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.NotFound("Empresa não encontrada."));

        if (request.Settings is { } settings)
        {
            var error = WhatsAppAssistantSettings.Apply(tenant, settings);
            if (error is not null) return OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.Validation(error));
        }

        if (!PlanCatalog.AllowsAdvancedAi(tenant.Plan) && !string.IsNullOrWhiteSpace(request.Instructions))
            return OperationResult<WhatsAppAssistantProfileDto>.Failure(OperationError.Validation("A personalização do tom da IA está no plano Pro ou Avançado."));
        tenant.WhatsappAiEnabled = request.Enabled;
        if (PlanCatalog.AllowsAdvancedAi(tenant.Plan))
            tenant.WhatsappAiInstructions = string.IsNullOrWhiteSpace(request.Instructions) ? null : request.Instructions.Trim();
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<WhatsAppAssistantProfileDto>.Success(
            new WhatsAppAssistantProfileDto(tenant.WhatsappAiEnabled, tenant.WhatsappAiInstructions, WhatsAppAssistantSettings.ToDto(tenant), PlanCatalog.AllowsAdvancedAi(tenant.Plan), PlanCatalog.AllowsOwnerAlerts(tenant.Plan)));
    }
}
