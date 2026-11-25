namespace M2K.Application.Features.Files.DTOs;

public record AttachmentDto(
    Guid Id,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string? TargetEntityType,
    Guid? TargetEntityId,
    string? Description,
    DateTimeOffset CreatedAt);

public record FileDownloadDto(
    Stream ContentStream,
    string FileName,
    string ContentType);
