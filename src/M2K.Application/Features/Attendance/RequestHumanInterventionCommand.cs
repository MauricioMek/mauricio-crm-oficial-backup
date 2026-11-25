using System.Text.Json;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Common;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Attendance;

public record HumanHandoffResult(bool Accepted, bool AlertSent, string ReplyToCustomer);

public record RequestHumanInterventionCommand(Guid TenantId, string Phone, int ReasonCode)
    : IRequest<OperationResult<HumanHandoffResult>>;

public class RequestHumanInterventionCommandHandler(IApplicationDbContext db)
    : IRequestHandler<RequestHumanInterventionCommand, OperationResult<HumanHandoffResult>>
{
    public const string AlreadyNotified = "O especialista já foi avisado nesta conversa. Aguarde o atendimento humano.";
    public const string Notified = "Avisei o especialista. O atendimento humano assume esta conversa a partir de agora.";

    public async Task<OperationResult<HumanHandoffResult>> Handle(RequestHumanInterventionCommand request, CancellationToken cancellationToken)
    {
        if (request.ReasonCode is < AttendanceSession.MinReasonCode or > AttendanceSession.MaxReasonCode)
            return OperationResult<HumanHandoffResult>.Failure(OperationError.Validation("O motivo deve ser um número de 1 a 6."));

        var phone = WhatsAppPhone.Normalize(request.Phone);
        var key = WhatsAppPhone.MatchKey(request.Phone);
        if (phone is null || key is null)
            return OperationResult<HumanHandoffResult>.Failure(OperationError.Validation("Telefone inválido."));

        var tenant = await db.Tenants.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.Id == request.TenantId && t.IsActive)
            .Select(t => new { t.EnableHumanHandoffAlerts, t.OwnerAlertPhone, t.Plan })
            .FirstOrDefaultAsync(cancellationToken);
        if (tenant is null)
            return OperationResult<HumanHandoffResult>.Failure(OperationError.NotFound("Empresa não encontrada."));

        var session = await db.AttendanceSessions.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.TenantId == request.TenantId && s.PhoneKey == key, cancellationToken);
        if (session is null)
        {
            session = new AttendanceSession(key, phone) { TenantId = request.TenantId };
            db.AttendanceSessions.Add(session);
        }

        if (!session.TryRequestHuman(request.ReasonCode, DateTime.UtcNow))
            return OperationResult<HumanHandoffResult>.Success(new HumanHandoffResult(false, false, AlreadyNotified));

        var alertSent = false;
        var owner = HumanHandoffReasons.DigitsOnly(tenant.OwnerAlertPhone);
        if (PlanCatalog.AllowsOwnerAlerts(tenant.Plan) && tenant.EnableHumanHandoffAlerts && owner.Length >= 12)
        {
            var customer = HumanHandoffReasons.DigitsOnly(phone);
            var text = $"""
                🔔 M2K Alerta: Atendimento Humano Solicitado!
                👤 Cliente: {phone}
                🏷️ Motivo: [{request.ReasonCode}] {HumanHandoffReasons.Label(request.ReasonCode)}
                👉 Conversar no WhatsApp: https://wa.me/{customer}
                """;
            db.OutboxMessages.Add(new CrmOutboxMessage("whatsapp.owner_alert", JsonSerializer.Serialize(new
            {
                to = owner,
                reasonCode = request.ReasonCode,
                text
            }))
            { TenantId = request.TenantId });
            alertSent = true;
        }

        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<HumanHandoffResult>.Success(new HumanHandoffResult(true, alertSent, Notified));
    }
}
