using System.Diagnostics;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Ai.DTOs;
using M2K.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace M2K.Application.Features.Ai.Commands.GenerateReplySuggestion;

public record GenerateReplySuggestionCommand(
    string IncomingMessage,
    Guid? ContactId = null) : IRequest<OperationResult<ReplySuggestionResultDto>>;

public class GenerateReplySuggestionCommandHandler(
    IApplicationDbContext context,
    ICrmAiService aiService,
    ITenantContext tenantContext) : IRequestHandler<GenerateReplySuggestionCommand, OperationResult<ReplySuggestionResultDto>>
{
    public async Task<OperationResult<ReplySuggestionResultDto>> Handle(
        GenerateReplySuggestionCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.IncomingMessage))
        {
            return OperationResult<ReplySuggestionResultDto>.Failure(
                OperationError.Validation("IncomingMessage is required."));
        }

        string? instructions = null;
        if (tenantContext.TenantId is { } tenantId)
        {
            instructions = await context.Tenants.IgnoreQueryFilters().AsNoTracking()
                .Where(t => t.Id == tenantId)
                .Select(t => t.WhatsappAiInstructions)
                .FirstOrDefaultAsync(cancellationToken);
        }

        var sw = Stopwatch.StartNew();
        var result = await aiService.SuggestReplyAsync(request.IncomingMessage, instructions, cancellationToken);
        sw.Stop();

        var prompt = $"Sugerir resposta em português do Brasil, voz fixa do atendimento, para: {request.IncomingMessage}";
        var log = new AiInteractionLog(
            "reply_suggestion",
            prompt,
            result.SuggestedReply,
            result.TokensUsed,
            sw.ElapsedMilliseconds,
            contactId: request.ContactId);

        context.AiInteractionLogs.Add(log);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<ReplySuggestionResultDto>.Success(result);
    }
}
