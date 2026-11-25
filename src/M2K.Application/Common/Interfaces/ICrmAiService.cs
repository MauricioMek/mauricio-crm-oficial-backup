using M2K.Application.Features.Ai.DTOs;
using M2K.Domain.Entities;

namespace M2K.Application.Common.Interfaces;

public interface ICrmAiService
{
    Task<LeadSummaryResultDto> SummarizeLeadAsync(Lead lead, List<Activity> recentActivities, CancellationToken cancellationToken = default);
    Task<ReplySuggestionResultDto> SuggestReplyAsync(string incomingMessage, string? companyInstructions = null, CancellationToken cancellationToken = default);
    Task<StructuredExtractionResultDto> ExtractDataAsync(string rawText, CancellationToken cancellationToken = default);
}
