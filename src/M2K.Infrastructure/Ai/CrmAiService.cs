using System.Text.RegularExpressions;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Ai.DTOs;
using M2K.Domain.Entities;

namespace M2K.Infrastructure.Ai;

public class CrmAiService : ICrmAiService
{
    public Task<LeadSummaryResultDto> SummarizeLeadAsync(
        Lead lead,
        List<Activity> recentActivities,
        CancellationToken cancellationToken = default)
    {
        var companyPart = string.IsNullOrWhiteSpace(lead.CompanyName) ? "individual prospect" : $"representing {lead.CompanyName}";
        var activityCount = recentActivities.Count;
        var summary = $"Lead {lead.Name} ({companyPart}) is currently in status '{lead.Status}'. There are {activityCount} logged activities in the timeline.";

        var insights = new List<string>
        {
            $"Engagement level: {(activityCount > 2 ? "High activity frequency" : "Early qualification phase")}",
            $"Contact readiness: {(string.IsNullOrWhiteSpace(lead.Email) && string.IsNullOrWhiteSpace(lead.Phone) ? "Missing contact channels" : "Direct channels available")}",
            $"Timeline history: {activityCount} logged interactions"
        };

        var nextAction = lead.Status == Domain.Enums.LeadStatus.Qualified
            ? "Schedule discovery meeting or demo presentation"
            : "Send nurture follow-up email and verify interest";

        var tokens = 120 + (summary.Length / 4);

        return Task.FromResult(new LeadSummaryResultDto(summary, insights, nextAction, tokens));
    }

    public Task<ReplySuggestionResultDto> SuggestReplyAsync(
        string incomingMessage,
        string? companyInstructions = null,
        CancellationToken cancellationToken = default)
    {
        var guidance = string.IsNullOrWhiteSpace(companyInstructions)
            ? "A equipe confirma o próximo passo."
            : companyInstructions.Trim();
        if (guidance.Length > 280) guidance = guidance[..280].TrimEnd() + "…";

        var reply = $"Oi! Recebi sua mensagem e vou te ajudar por aqui. {guidance} Se for preço ou prazo, eu não invento: a equipe confirma antes.";
        var tokens = 80 + (reply.Length / 4);
        return Task.FromResult(new ReplySuggestionResultDto(reply, tokens));
    }

    public Task<StructuredExtractionResultDto> ExtractDataAsync(
        string rawText,
        CancellationToken cancellationToken = default)
    {
        string? name = null;
        string? email = null;
        string? phone = null;
        string? company = null;
        string intent = "general_inquiry";

        // Regex for email
        var emailMatch = Regex.Match(rawText, @"[\w\.-]+@[\w\.-]+\.\w+");
        if (emailMatch.Success)
        {
            email = emailMatch.Value;
        }

        // Regex for phone
        var phoneMatch = Regex.Match(rawText, @"(?:\+?\d{1,3}[-.\s]?)?\(?\d{2,4}\)?[-.\s]?\d{3,5}[-.\s]?\d{3,5}");
        if (phoneMatch.Success && phoneMatch.Value.Length >= 8)
        {
            phone = phoneMatch.Value.Trim();
        }

        var nameMatch = Regex.Match(rawText, @"(?:nome|name):\s*([^,\n\r]+)", RegexOptions.IgnoreCase);
        if (nameMatch.Success)
        {
            name = nameMatch.Groups[1].Value.Trim();
        }

        var companyMatch = Regex.Match(rawText, @"(?:empresa|company):\s*([^,\n\r]+)", RegexOptions.IgnoreCase);
        if (companyMatch.Success)
        {
            company = companyMatch.Groups[1].Value.Trim();
        }

        if (name == null)
        {
            var lines = rawText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (lines.Length > 0 && !lines[0].Contains('@') && lines[0].Length < 50)
            {
                name = lines[0].Trim();
            }
        }

        if (rawText.Contains("preço", StringComparison.OrdinalIgnoreCase) ||
            rawText.Contains("quote", StringComparison.OrdinalIgnoreCase) ||
            rawText.Contains("orçamento", StringComparison.OrdinalIgnoreCase))
        {
            intent = "pricing_request";
        }
        else if (rawText.Contains("demo", StringComparison.OrdinalIgnoreCase) ||
                 rawText.Contains("apresentação", StringComparison.OrdinalIgnoreCase))
        {
            intent = "demo_request";
        }

        var tokens = 95 + (rawText.Length / 4);

        return Task.FromResult(new StructuredExtractionResultDto(name, email, phone, company, intent, tokens));
    }
}
