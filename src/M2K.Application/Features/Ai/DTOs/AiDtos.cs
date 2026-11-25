namespace M2K.Application.Features.Ai.DTOs;

public record LeadSummaryResultDto(
    string Summary,
    List<string> KeyInsights,
    string NextBestAction,
    int TokensUsed);

public record ReplySuggestionResultDto(
    string SuggestedReply,
    int TokensUsed);

public record StructuredExtractionResultDto(
    string? Name,
    string? Email,
    string? Phone,
    string? Company,
    string? Intent,
    int TokensUsed);

public record AiInteractionLogDto(
    Guid Id,
    string Feature,
    string Prompt,
    string Response,
    int TokensUsed,
    long LatencyMs,
    Guid? LeadId,
    Guid? ContactId,
    DateTimeOffset CreatedAtUtc);
