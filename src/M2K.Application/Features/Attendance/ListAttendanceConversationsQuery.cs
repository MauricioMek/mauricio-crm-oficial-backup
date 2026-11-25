using Foundation.Core.Abstractions;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Webhooks.WhatsApp;
using M2K.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Attendance;

public record AttendanceConversationDto(
    string Phone,
    string DisplayName,
    string? LastMessage,
    DateTimeOffset? LastMessageAt,
    bool IsAiMuted,
    bool NeedsHumanAttention,
    int? ReasonCode,
    string? ReasonLabel);

public record ListAttendanceConversationsQuery : IRequest<OperationResult<IReadOnlyList<AttendanceConversationDto>>>;

public class ListAttendanceConversationsQueryHandler(IApplicationDbContext db, ITenantContext tenantContext)
    : IRequestHandler<ListAttendanceConversationsQuery, OperationResult<IReadOnlyList<AttendanceConversationDto>>>
{
    public async Task<OperationResult<IReadOnlyList<AttendanceConversationDto>>> Handle(ListAttendanceConversationsQuery request, CancellationToken cancellationToken)
    {
        if (tenantContext.TenantId is null)
            return OperationResult<IReadOnlyList<AttendanceConversationDto>>.Failure(OperationError.Unauthorized("A valid tenant context is required."));

        var sessions = await db.AttendanceSessions.AsNoTracking().ToListAsync(cancellationToken);
        var messages = await db.CommunicationMessages.AsNoTracking()
            .Where(m => m.Channel == CommunicationChannel.WhatsApp)
            .OrderByDescending(m => m.CreatedAtUtc)
            .Take(200)
            .Select(m => new { m.Direction, m.Sender, m.Recipient, m.Body, m.CreatedAtUtc })
            .ToListAsync(cancellationToken);

        var byKey = new Dictionary<string, AttendanceConversationDto>();
        foreach (var message in messages)
        {
            var raw = message.Direction == MessageDirection.Inbound ? message.Sender : message.Recipient;
            var phone = WhatsAppPhone.Normalize(raw);
            var key = WhatsAppPhone.MatchKey(raw);
            if (phone is null || key is null || byKey.ContainsKey(key)) continue;
            var session = sessions.FirstOrDefault(s => s.PhoneKey == key);
            byKey[key] = Row(phone, message.Body, message.CreatedAtUtc, session);
        }

        foreach (var session in sessions.Where(s => !byKey.ContainsKey(s.PhoneKey)))
            byKey[session.PhoneKey] = Row(session.Phone, null, session.HumanAttentionRequestedAt, session);

        IReadOnlyList<AttendanceConversationDto> items = byKey.Values
            .OrderByDescending(c => c.NeedsHumanAttention)
            .ThenByDescending(c => c.LastMessageAt)
            .ToList();
        return OperationResult<IReadOnlyList<AttendanceConversationDto>>.Success(items);
    }

    private static AttendanceConversationDto Row(string phone, string? body, DateTime? at, Domain.Entities.AttendanceSession? session) =>
        Row(phone, body, at is null ? null : new DateTimeOffset(DateTime.SpecifyKind(at.Value, DateTimeKind.Utc)), session);

    private static AttendanceConversationDto Row(string phone, string? body, DateTimeOffset? at, Domain.Entities.AttendanceSession? session) =>
        new(phone, phone, body, at, session?.IsAiMuted ?? false, session?.NeedsHumanAttention ?? false,
            session?.HumanAttentionReasonCode, session?.HumanAttentionReasonCode is { } code ? HumanHandoffReasons.Label(code) : null);
}
