namespace M2K.Domain.Events;

public record LeadQualified(Guid LeadId);
public record LeadConverted(Guid LeadId, string Name, string? Email, string? Phone, string? CompanyName);
public record LeadCreated(Guid LeadId);
