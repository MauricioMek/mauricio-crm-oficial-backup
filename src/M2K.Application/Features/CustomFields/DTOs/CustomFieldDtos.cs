using M2K.Domain.Enums;

namespace M2K.Application.Features.CustomFields.DTOs;

public record CustomFieldDefinitionDto(
    Guid Id,
    string EntityType,
    string FieldKey,
    string Label,
    CustomFieldType DataType,
    bool IsRequired,
    List<string>? Options,
    string? DefaultValue,
    DateTimeOffset CreatedAtUtc);
