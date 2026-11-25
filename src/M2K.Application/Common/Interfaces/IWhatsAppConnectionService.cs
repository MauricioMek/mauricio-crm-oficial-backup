using M2K.Application.Features.WhatsApp;

namespace M2K.Application.Common.Interfaces;

public interface IWhatsAppConnectionService
{
    Task<WhatsAppConnectionSnapshotDto> GetStatusAsync(CancellationToken cancellationToken);
    Task<WhatsAppConnectionSnapshotDto> PrepareAsync(CancellationToken cancellationToken);
    Task<WhatsAppConnectionSnapshotDto> DisconnectAsync(CancellationToken cancellationToken);
}
