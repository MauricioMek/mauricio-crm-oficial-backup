namespace M2K.Domain.Models;

public record CrmFormFieldDefinition(
    string Id,
    string Label,
    string Type,
    bool Required,
    List<string>? Options = null,
    int Order = 0);
