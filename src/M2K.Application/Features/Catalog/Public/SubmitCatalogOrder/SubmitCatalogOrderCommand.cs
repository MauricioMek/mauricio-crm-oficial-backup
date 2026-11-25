using FluentValidation;
using Foundation.Core.Models;
using Foundation.Domain.Primitives;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Catalog.PersonalLinks;
using M2K.Application.Features.Products;
using M2K.Application.Features.Webhooks.WhatsApp;
using System.Text.Json;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Catalog.Public.SubmitCatalogOrder;

public record SubmitCatalogOrderResult(
    Guid LeadId,
    Guid OrderId,
    Guid? CalendarEventId = null,
    string Fulfillment = "pickup",
    decimal FreightAmount = 0m,
    decimal Total = 0m,
    string PaymentMethod = "counter",
    decimal? ChangeFor = null)
{
    /// <summary>Legacy name of <see cref="OrderId"/>: catalog orders are no longer sales opportunities.</summary>
    public Guid OpportunityId => OrderId;
}

public record CatalogOrderLine(Guid ProductId, int Quantity, string? Notes = null);

public record SubmitCatalogOrderCommand(
    Guid TenantId,
    string CustomerName,
    string CustomerPhone,
    string? CustomerEmail = null,
    string? Notes = null,
    IReadOnlyList<CatalogOrderLine>? Items = null,
    Guid ProductId = default,
    DateOnly? PreferredDate = null,
    string? PreferredTimeSlot = null,
    // "pickup" (default) or "delivery". For delivery the freight is recomputed here: the browser never sets the price.
    string? Fulfillment = null,
    string? DeliveryZip = null,
    string? DeliveryStreet = null,
    string? DeliveryNumber = null,
    string? DeliveryComplement = null,
    string? DeliveryDistrict = null,
    string? DeliveryCity = null,
    // pix | money | credit_card | debit_card | counter. Empty means pay at the counter.
    string? PaymentMethod = null,
    decimal? ChangeFor = null,
    DateOnly? ScheduledDate = null,
    string? ScheduledTimeSlot = null,
    string? ServiceModality = null,
    // Opaque code of the customer's personal link. When valid, its verified WhatsApp replaces CustomerPhone.
    string? PersonalCode = null,
    // Optional second number for the courier (gift, doorman). Never becomes the customer's identity.
    string? DeliveryContactPhone = null) : IRequest<OperationResult<SubmitCatalogOrderResult>>;

public class SubmitCatalogOrderCommandValidator : AbstractValidator<SubmitCatalogOrderCommand>
{
    public SubmitCatalogOrderCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.CustomerPhone).NotEmpty().MaximumLength(40)
            .Must(HasValidBrazilianPhone)
            .WithMessage("Informe um telefone válido com DDD.");
        RuleFor(x => x.DeliveryContactPhone).MaximumLength(40)
            .Must(p => string.IsNullOrWhiteSpace(p) || HasValidBrazilianPhone(p))
            .WithMessage("Informe um telefone válido com DDD para a entrega.");
        RuleFor(x => x.PersonalCode).MaximumLength(12);
        RuleFor(x => x.CustomerEmail).MaximumLength(200).EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.CustomerEmail));
        RuleFor(x => x.Notes).MaximumLength(2000);
        RuleFor(x => x.PreferredDate)
            .Must(d => d is null || (d.Value >= TodayInBrazil() && d.Value <= TodayInBrazil().AddYears(1)))
            .WithMessage("Informe uma data de atendimento entre hoje e os próximos 12 meses.");
        RuleFor(x => x.PreferredTimeSlot)
            .Must(slot => string.IsNullOrWhiteSpace(slot) || TryResolveTime(slot, out _))
            .WithMessage("Período inválido. Use manhã, tarde, noite ou um horário HH:mm.");
        RuleFor(x => x.ScheduledDate)
            .Must(d => d is null || (d.Value >= TodayInBrazil() && d.Value <= TodayInBrazil().AddYears(1)))
            .WithMessage("Informe uma data de atendimento entre hoje e os próximos 12 meses.");
        RuleFor(x => x).Must(x => Lines(x).Count > 0)
            .WithMessage("Selecione ao menos um serviço.");
        RuleFor(x => x.Fulfillment)
            .Must(f => string.IsNullOrWhiteSpace(f) || f.Trim().ToLowerInvariant() is "pickup" or "delivery")
            .WithMessage("Escolha entrega ou retirada.");
        RuleFor(x => x.DeliveryComplement).MaximumLength(100);
        RuleFor(x => x.PaymentMethod)
            .Must(m => string.IsNullOrWhiteSpace(m) || PaymentMethods.Contains(m.Trim().ToLowerInvariant()))
            .WithMessage("Escolha uma forma de pagamento válida.");
        RuleFor(x => x.ChangeFor).InclusiveBetween(0.01m, 100_000m).When(x => x.ChangeFor.HasValue)
            .WithMessage("Informe um valor de troco válido.");
        RuleFor(x => x.ServiceModality)
            .Must(m => string.IsNullOrWhiteSpace(m) || ModalityKey(m) is not null)
            .WithMessage("Modalidade inválida. Use presencial, online ou domicílio.");
        RuleFor(x => x.ScheduledTimeSlot)
            .Must(slot => string.IsNullOrWhiteSpace(slot) || TryResolveTime(slot, out _))
            .WithMessage("Período inválido. Use manhã, tarde, noite ou um horário HH:mm.");
        // Delivery requirements are checked by the handler after item types are loaded. A service request must
        // never be forced through physical-address validation merely because an old client sent fulfillment=delivery.
        RuleFor(x => x.DeliveryZip).MaximumLength(12);
        RuleFor(x => x.DeliveryStreet).MaximumLength(200);
        RuleFor(x => x.DeliveryNumber).MaximumLength(20);
        RuleFor(x => x.DeliveryDistrict).MaximumLength(120);
        RuleFor(x => x.DeliveryCity).MaximumLength(120);
        RuleForEach(x => x.Items).ChildRules(line =>
        {
            line.RuleFor(i => i.ProductId).NotEmpty();
            line.RuleFor(i => i.Quantity).InclusiveBetween(1, 99);
            line.RuleFor(i => i.Notes).MaximumLength(200);
        });
    }

    internal static readonly string[] PaymentMethods = ["pix", "money", "credit_card", "debit_card", "counter", "cash", "card", "pay_on_pickup"];

    internal static string PaymentKey(string? method)
    {
        var key = string.IsNullOrWhiteSpace(method) ? "counter" : method.Trim().ToLowerInvariant();
        return key switch
        {
            "cash" => "money",
            "card" => "credit_card",
            "pay_on_pickup" => "counter",
            _ => key
        };
    }

    internal static string PaymentLine(string key, decimal? changeFor)
    {
        if (key == "money" && changeFor is { } change)
            return $"Pagamento: Dinheiro (Troco para {change.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))})";
        return key switch
        {
            "pix" => "Pagamento: Pix na entrega",
            "money" => "Pagamento: Dinheiro",
            "credit_card" => "Pagamento: Cartão de crédito",
            "debit_card" => "Pagamento: Cartão de débito",
            _ => "Pagamento: Pagar no balcão"
        };
    }

    internal static bool IsDelivery(string? fulfillment) => string.Equals(fulfillment?.Trim(), "delivery", StringComparison.OrdinalIgnoreCase);

    internal static string? ModalityKey(string? modality)
    {
        var key = (modality ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "presencial" or "in_person" => "presencial",
            "online" => "online",
            "domicilio" or "domicílio" or "home" => "domicilio",
            _ => null
        };
    }

    internal static string ModalityLabel(string key) => key switch
    {
        "online" => "Online",
        "domicilio" => "Domicílio",
        _ => "Presencial"
    };

    internal static ServiceModality ToFlag(string key) => key switch
    {
        "online" => ServiceModality.Online,
        "domicilio" => ServiceModality.Home,
        _ => ServiceModality.InPerson
    };

    internal static string SlotLabel(string? slot)
    {
        var key = (slot ?? string.Empty).Trim().ToLowerInvariant();
        return key switch
        {
            "manha" or "manhã" => "Manhã",
            "tarde" => "Tarde",
            "noite" => "Noite",
            _ => string.IsNullOrWhiteSpace(slot) ? "Manhã" : slot.Trim()
        };
    }

    // DDD + number (10-11 digits), optionally prefixed by the country code 55 (12-13 digits).
    internal static bool HasValidBrazilianPhone(string? phone)
    {
        var digits = new string((phone ?? string.Empty).Where(char.IsDigit).ToArray());
        return digits.Length is >= 10 and <= 11 || (digits.StartsWith("55") && digits.Length is >= 12 and <= 13);
    }

    // America/Sao_Paulo has had no DST since 2019: a fixed UTC-3 offset is accurate for scheduling.
    internal static readonly TimeSpan BrazilOffset = TimeSpan.FromHours(-3);

    public static DateOnly TodayInBrazil() => DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(BrazilOffset).DateTime);

    // "manhã" 09:00, "tarde" 14:00, "noite" 18:30, or an explicit HH:mm. Empty => 09:00.
    internal static bool TryResolveTime(string? slot, out TimeOnly time)
    {
        var key = (slot ?? string.Empty).Trim().ToLowerInvariant();
        switch (key)
        {
            case "":
            case "manha":
            case "manhã":
                time = new TimeOnly(9, 0); return true;
            case "tarde":
                time = new TimeOnly(14, 0); return true;
            case "noite":
                time = new TimeOnly(18, 30); return true;
            default:
                return TimeOnly.TryParseExact(key, "HH:mm", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out time);
        }
    }

    internal static List<CatalogOrderLine> Lines(SubmitCatalogOrderCommand request)
    {
        if (request.Items is { Count: > 0 })
            return request.Items.Where(i => i.Quantity > 0).ToList();
        return request.ProductId == Guid.Empty
            ? []
            : [new CatalogOrderLine(request.ProductId, 1)];
    }
}

public class SubmitCatalogOrderCommandHandler(
    IApplicationDbContext db,
    IAuditService auditService,
    IDeliveryDistanceLookup? distances = null)
    : IRequestHandler<SubmitCatalogOrderCommand, OperationResult<SubmitCatalogOrderResult>>
{
    public async Task<OperationResult<SubmitCatalogOrderResult>> Handle(
        SubmitCatalogOrderCommand request,
        CancellationToken cancellationToken)
    {
        var tenantInfo = await db.Tenants.AsNoTracking()
            .Where(t => t.Id == request.TenantId && t.IsActive)
            .Select(t => new { t.Plan, t.OwnerAlertPhone, t.EnableHumanHandoffAlerts, t.DeliveryOriginZipCode, t.DeliveryBaseFee, t.DeliveryFranchiseKm, t.DeliveryPricePerKm, t.PickupAddress })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenantInfo is null)
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.NotFound("Catálogo não encontrado."));
        }

        // Identity lock: an order that comes from a personal link is always saved under the link's verified WhatsApp,
        // whatever the browser sends in CustomerPhone. The code is only a parameterized lookup key (see FindAsync).
        var customerPhone = request.CustomerPhone.Trim();
        if (!string.IsNullOrWhiteSpace(request.PersonalCode))
        {
            var personal = await PersonalDeliveryCodes.FindAsync(
                db.CustomerPersonalLinks.IgnoreQueryFilters().AsNoTracking().Where(l => l.TenantId == request.TenantId),
                request.PersonalCode.Trim(), cancellationToken);
            if (personal is null || personal.ExpiresAtUtc <= DateTime.UtcNow)
            {
                return OperationResult<SubmitCatalogOrderResult>.Failure(
                    OperationError.NotFound("Link pessoal não encontrado ou expirado."));
            }
            customerPhone = personal.Phone;
        }

        var lines = SubmitCatalogOrderCommandValidator.Lines(request);
        var ids = lines.Select(l => l.ProductId).Distinct().ToList();
        var products = await db.Products.IgnoreQueryFilters()
            .Where(p => ids.Contains(p.Id) && p.TenantId == request.TenantId && p.IsActive)
            .ToListAsync(cancellationToken);
        if (products.Count != ids.Count)
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.NotFound("Serviço não encontrado neste catálogo."));
        }

        var currency = products[0].Currency;
        if (products.Any(p => p.Currency != currency))
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation("O pedido mistura moedas diferentes."));
        }

        var priced = lines.Select(line =>
        {
            var product = products.Single(p => p.Id == line.ProductId);
            return (product, line.Quantity, Total: product.UnitPrice * line.Quantity, Note: line.Notes?.Trim());
        }).ToList();
        var itemsTotal = priced.Sum(x => x.Total);
        var hasPhysical = priced.Any(x => x.product.Type == ProductType.Product);
        var services = priced.Where(x => x.product.Type == ProductType.Service).ToList();
        if (hasPhysical && services.Count > 0)
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation("Não é possível misturar agendamento de serviços com produtos físicos no mesmo pedido. Por favor, conclua o agendamento e o pedido separadamente."));
        }

        var scheduleDate = request.ScheduledDate ?? request.PreferredDate;
        var scheduleSlot = request.ScheduledTimeSlot ?? request.PreferredTimeSlot;
        if (services.Count > 0 && scheduleDate is null)
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation("Escolha a data do agendamento."));
        }
        if (services.Count > 0 && string.IsNullOrWhiteSpace(scheduleSlot))
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation("Escolha o horário do agendamento."));
        }

        var modalityKey = SubmitCatalogOrderCommandValidator.ModalityKey(request.ServiceModality);
        if (services.Count > 0)
        {
            if (modalityKey is not null)
            {
                var flag = SubmitCatalogOrderCommandValidator.ToFlag(modalityKey);
                if (services.Any(s => s.product.ServiceModalities != ServiceModality.None && !s.product.ServiceModalities.HasFlag(flag)))
                {
                    return OperationResult<SubmitCatalogOrderResult>.Failure(
                        OperationError.Validation("Este serviço não está disponível nessa modalidade."));
                }
            }
            else
            {
                // No modality sent (older client): take the first one every service in the cart accepts.
                var common = services.Aggregate(
                    ServiceModality.InPerson | ServiceModality.Online | ServiceModality.Home,
                    (acc, s) => s.product.ServiceModalities == ServiceModality.None ? acc : acc & s.product.ServiceModalities);
                if (common == ServiceModality.None)
                {
                    return OperationResult<SubmitCatalogOrderResult>.Failure(
                        OperationError.Validation("Os serviços escolhidos não têm uma modalidade de atendimento em comum. Faça pedidos separados."));
                }

                modalityKey = ServiceModalityMap.ToNames(common)[0];
            }
        }

        // Delivery: the fee comes from the company's own freight rule, never from the request.
        // Freight applies only to physical goods. A service appointment never pays product delivery.
        var isDelivery = hasPhysical && SubmitCatalogOrderCommandValidator.IsDelivery(request.Fulfillment);
        var freight = 0m;
        string deliveryDescription = string.Empty;
        if (isDelivery)
        {
            var origin = WhatsAppFreight.NormalizeZip(tenantInfo.DeliveryOriginZipCode);
            var destination = WhatsAppFreight.NormalizeZip(request.DeliveryZip);
            if (destination is null)
            {
                return OperationResult<SubmitCatalogOrderResult>.Failure(
                    OperationError.Validation("Informe um CEP com 8 dígitos."));
            }
            if (string.IsNullOrWhiteSpace(request.DeliveryStreet))
                return OperationResult<SubmitCatalogOrderResult>.Failure(OperationError.Validation("Informe a rua."));
            if (string.IsNullOrWhiteSpace(request.DeliveryNumber))
                return OperationResult<SubmitCatalogOrderResult>.Failure(OperationError.Validation("Informe o número."));
            if (string.IsNullOrWhiteSpace(request.DeliveryDistrict))
                return OperationResult<SubmitCatalogOrderResult>.Failure(OperationError.Validation("Informe o bairro."));
            if (string.IsNullOrWhiteSpace(request.DeliveryCity))
                return OperationResult<SubmitCatalogOrderResult>.Failure(OperationError.Validation("Informe a cidade."));
            if (origin is null || tenantInfo.DeliveryPricePerKm <= 0 || distances is null)
            {
                return OperationResult<SubmitCatalogOrderResult>.Failure(
                    OperationError.Validation("Esta empresa não faz entregas por CEP. Escolha retirada."));
            }
            if (!string.Equals(currency, "BRL", StringComparison.OrdinalIgnoreCase))
            {
                return OperationResult<SubmitCatalogOrderResult>.Failure(
                    OperationError.Validation("A entrega só está disponível para pedidos em reais."));
            }

            var distance = await distances.DistanceKmAsync(request.TenantId, origin, destination, cancellationToken);
            if (distance is null)
            {
                return OperationResult<SubmitCatalogOrderResult>.Failure(
                    OperationError.Validation("Não foi possível calcular o frete para este CEP. Tente novamente ou escolha retirada."));
            }

            freight = WhatsAppFreight.Amount(distance.Value, tenantInfo.DeliveryBaseFee, tenantInfo.DeliveryFranchiseKm, tenantInfo.DeliveryPricePerKm);
            var complement = string.IsNullOrWhiteSpace(request.DeliveryComplement) ? string.Empty : $", {request.DeliveryComplement.Trim()}";
            deliveryDescription =
                $"Entrega: {request.DeliveryStreet!.Trim()}, {request.DeliveryNumber!.Trim()}{complement} - {request.DeliveryDistrict!.Trim()}, {request.DeliveryCity!.Trim()} - CEP {destination[..5]}-{destination[5..]} (frete {freight:0.00} {currency})";
        }
        else if (hasPhysical || services.Count == 0)
        {
            deliveryDescription = string.IsNullOrWhiteSpace(tenantInfo.PickupAddress)
                ? "Retirada na unidade (sem taxa de entrega)"
                : $"Retirada na unidade: {tenantInfo.PickupAddress.Trim()} (sem taxa de entrega)";
        }

        if (services.Count > 0)
        {
            var serviceLine = "Atendimento de serviço (sem frete de entrega)";
            deliveryDescription = deliveryDescription.Length == 0 ? serviceLine : $"{deliveryDescription}\n{serviceLine}";
        }

        var amount = itemsTotal + freight;

        // Payment: pay-at-counter only makes sense when the customer comes to the store; change only for cash.
        var payment = SubmitCatalogOrderCommandValidator.PaymentKey(request.PaymentMethod);
        if (payment == "counter" && isDelivery && !string.IsNullOrWhiteSpace(request.PaymentMethod))
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation("Para entrega, escolha Pix, cartão ou dinheiro."));
        }
        if (request.ChangeFor is { } informedChange && informedChange < amount)
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation($"O troco deve ser para um valor igual ou maior que o total ({amount:0.00})."));
        }
        if (request.ChangeFor is not null && payment != "money")
        {
            return OperationResult<SubmitCatalogOrderResult>.Failure(
                OperationError.Validation("O troco só se aplica a pagamento em dinheiro."));
        }
        var paymentLine = SubmitCatalogOrderCommandValidator.PaymentLine(payment, request.ChangeFor);

        var itemNotes = string.Join("\n", priced.Select(x => $"- {x.product.Name} x{x.Quantity} = {x.Total:0.00} {x.product.Currency}" + (string.IsNullOrEmpty(x.Note) ? string.Empty : $" ({x.Note})")));
        string scheduleNote = string.Empty;
        if (services.Count > 0 && scheduleDate is { } day)
        {
            var duration = services.Sum(s => (s.product.EstimatedDurationMinutes ?? 0) * s.Quantity);
            var modality = SubmitCatalogOrderCommandValidator.ModalityLabel(modalityKey ?? "presencial");
            var durationText = duration > 0 ? $" | Duração: {duration} min" : string.Empty;
            scheduleNote = $"Agendamento solicitado para {day:dd/MM/yyyy} - {SubmitCatalogOrderCommandValidator.SlotLabel(scheduleSlot)} ({modality}){durationText}";
        }
        if (!string.IsNullOrWhiteSpace(request.DeliveryContactPhone))
        {
            var contactLine = $"Contato na entrega (recado/portaria): {request.DeliveryContactPhone.Trim()}";
            deliveryDescription = deliveryDescription.Length == 0 ? contactLine : $"{deliveryDescription}\n{contactLine}";
        }
        var notes = $"Pedido pelo catálogo digital:\n{itemNotes}\n{deliveryDescription}\nTotal: {amount:0.00} {currency}\n{paymentLine}";
        if (scheduleNote.Length > 0) notes += $"\n{scheduleNote}";
        if (!string.IsNullOrWhiteSpace(request.Notes)) notes += $"\n{request.Notes.Trim()}";
        var title = priced.Count == 1 ? priced[0].product.Name : $"Pedido do catálogo ({priced.Count} itens)";

        var lead = new Lead(
            request.CustomerName.Trim(),
            request.CustomerEmail?.Trim(),
            customerPhone,
            companyName: null,
            source: "catalogo_digital")
        {
            TenantId = request.TenantId
        };
        lead.UpdateDetails(lead.Name, lead.Email, lead.Phone, null, notes);

        // Physical orders go to the operational belt. Service orders are identified by Kind=service and live in
        // the Agenda through their linked CalendarEvent. Neither flow becomes a sales opportunity.
        DateTimeOffset? scheduledAt = null;
        if (services.Count > 0
            && scheduleDate is { } scheduledDay
            && SubmitCatalogOrderCommandValidator.TryResolveTime(scheduleSlot, out var scheduledTime))
        {
            scheduledAt = new DateTimeOffset(scheduledDay.ToDateTime(scheduledTime), SubmitCatalogOrderCommandValidator.BrazilOffset).ToUniversalTime();
        }

        var orderKind = hasPhysical ? (isDelivery ? "delivery" : "pickup") : (services.Count > 0 ? "service" : "pickup");
        var itemsText = string.Join("\n", priced.Select(x =>
            $"{x.Quantity}x {x.product.Name} — {x.Total:0.00} {x.product.Currency}" + (string.IsNullOrEmpty(x.Note) ? string.Empty : $" ({x.Note})")));
        var order = new CustomerOrder(
            request.TenantId,
            lead.Id,
            lead.Name,
            customerPhone,
            orderKind,
            amount,
            currency,
            itemsText,
            priced.Sum(x => x.Quantity),
            deliveryDescription,
            paymentLine.Replace("Pagamento: ", string.Empty),
            string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            scheduledAt,
            services.Count > 0 ? SubmitCatalogOrderCommandValidator.ModalityLabel(modalityKey ?? "presencial") : null,
            freight);

        db.Leads.Add(lead);
        db.CustomerOrders.Add(order);

        // Only service orders become visible appointments. Physical orders never leak into the Agenda even when a
        // legacy client happens to send the old preferred-date fields.
        Guid? calendarEventId = null;
        if (services.Count > 0
            && scheduleDate is { } preferredDate
            && SubmitCatalogOrderCommandValidator.TryResolveTime(scheduleSlot, out var time))
        {
            // Npgsql only accepts offset 0 for timestamptz: store the Brasilia wall-clock time as UTC.
            var startAt = new DateTimeOffset(preferredDate.ToDateTime(time), SubmitCatalogOrderCommandValidator.BrazilOffset).ToUniversalTime();
            var serviceMinutes = services.Sum(x => (x.product.EstimatedDurationMinutes ?? 0) * x.Quantity);
            var appointmentMinutes = serviceMinutes > 0 ? Math.Min(serviceMinutes, 24 * 60) : 60;
            var eventTitle = $"[Catálogo] {lead.Name} — {title}";
            var calendarEvent = new CalendarEvent(
                eventTitle.Length > 200 ? eventTitle[..200] : eventTitle,
                $"{notes}\nTelefone: {lead.Phone}",
                CalendarEventType.Meeting,
                startAt,
                startAt.AddMinutes(appointmentMinutes),
                leadId: lead.Id)
            {
                TenantId = request.TenantId
            };
            db.CalendarEvents.Add(calendarEvent);
            calendarEventId = calendarEvent.Id;
        }

        var owner = new string((tenantInfo.OwnerAlertPhone ?? "").Where(char.IsDigit).ToArray());
        if (PlanCatalog.AllowsOwnerAlerts(tenantInfo.Plan) && tenantInfo.EnableHumanHandoffAlerts && owner.Length >= 12)
        {
            db.OutboxMessages.Add(new CrmOutboxMessage("whatsapp.owner_alert", JsonSerializer.Serialize(new
            {
                to = owner,
                reasonCode = 0,
                text = $"🔔 M2K Alerta: novo pedido de {lead.Name} ({lead.Phone}). Total {amount:0.00} {currency}."
            }))
            { TenantId = request.TenantId });
        }

        await db.SaveChangesAsync(cancellationToken);

        await auditService.RecordAsync(
            "crm.catalog.order",
            "CustomerOrder",
            order.Id.ToString(),
            new Dictionary<string, object?>
            {
                ["tenantId"] = request.TenantId.ToString(),
                ["leadId"] = lead.Id.ToString(),
                ["amount"] = amount,
                ["fulfillment"] = orderKind,
                ["freight"] = freight,
                ["payment"] = payment,
                ["currency"] = currency,
                ["items"] = priced.Count,
                ["calendarEventId"] = calendarEventId?.ToString(),
                ["source"] = "catalogo_digital"
            },
            cancellationToken);

        return OperationResult<SubmitCatalogOrderResult>.Success(
            new SubmitCatalogOrderResult(lead.Id, order.Id, calendarEventId, orderKind, freight, amount, payment, payment == "money" ? request.ChangeFor : null));
    }
}
