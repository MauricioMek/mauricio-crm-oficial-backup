using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Attendance;

public record ToggleConversationAiCommand(string Phone, bool? IsAiMuted = null) : IRequest<OperationResult<bool>>;

public class ToggleConversationAiCommandHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<ToggleConversationAiCommand, OperationResult<bool>>
{
    public async Task<OperationResult<bool>> Handle(ToggleConversationAiCommand request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is not { } tenantId)
            return OperationResult<bool>.Failure(OperationError.Unauthorized("A valid tenant context is required."));

        var phone = WhatsAppPhone.Normalize(request.Phone);
        var key = WhatsAppPhone.MatchKey(request.Phone);
        if (phone is null || key is null)
            return OperationResult<bool>.Failure(OperationError.Validation("Telefone inválido."));

        var session = await db.AttendanceSessions.FirstOrDefaultAsync(s => s.PhoneKey == key, cancellationToken);
        if (session is null)
        {
            session = new AttendanceSession(key, phone);
            db.AttendanceSessions.Add(session);
        }

        session.SetAiMuted(request.IsAiMuted ?? !session.IsAiMuted, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
        return OperationResult<bool>.Success(session.IsAiMuted);
    }
}
