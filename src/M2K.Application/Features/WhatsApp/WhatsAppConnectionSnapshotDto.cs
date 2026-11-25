namespace M2K.Application.Features.WhatsApp;

public sealed record WhatsAppConnectionSnapshotDto(
    bool IsConnected,
    string? ConnectedPhone,
    string? QrCodeBase64,
    string? PairingCode,
    string? State,
    string InstanceName);
