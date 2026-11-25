using System.Diagnostics;
using Foundation.Core.Models;
using M2K.Application.Common.Interfaces;
using M2K.Application.Features.Ai.DTOs;
using M2K.Domain.Entities;
using MediatR;

namespace M2K.Application.Features.Ai.Commands.ExtractStructuredData;

public record ExtractStructuredDataCommand(string RawText) : IRequest<OperationResult<StructuredExtractionResultDto>>;

public class ExtractStructuredDataCommandHandler(
    IApplicationDbContext context,
    ICrmAiService aiService) : IRequestHandler<ExtractStructuredDataCommand, OperationResult<StructuredExtractionResultDto>>
{
    public async Task<OperationResult<StructuredExtractionResultDto>> Handle(
        ExtractStructuredDataCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RawText))
        {
            return OperationResult<StructuredExtractionResultDto>.Failure(
                OperationError.Validation("RawText is required."));
        }

        var sw = Stopwatch.StartNew();
        var result = await aiService.ExtractDataAsync(request.RawText, cancellationToken);
        sw.Stop();

        var prompt = $"Extract structured entity data from text: {request.RawText}";
        var response = $"Name: {result.Name}, Email: {result.Email}, Phone: {result.Phone}, Company: {result.Company}";

        var log = new AiInteractionLog(
            "data_extraction",
            prompt,
            response,
            result.TokensUsed,
            sw.ElapsedMilliseconds);

        context.AiInteractionLogs.Add(log);
        await context.SaveChangesAsync(cancellationToken);

        return OperationResult<StructuredExtractionResultDto>.Success(result);
    }
}
