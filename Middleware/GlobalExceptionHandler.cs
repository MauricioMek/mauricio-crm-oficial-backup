using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace M2K_n8n_Saas.Middleware;

/// <summary>
/// Central exception handler. Converts unhandled exceptions into RFC 7807
/// ProblemDetails responses so error handling stays consistent and no
/// stack traces leak to clients. Registered via app.UseExceptionHandler().
/// </summary>
public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (status, title, errors) = Map(exception);

        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        }
        else
        {
            logger.LogWarning(exception, "Handled exception: {Message}", exception.Message);
        }

        httpContext.Response.StatusCode = status;

        var problemDetails = new ProblemDetails
        {
            Status = status,
            Title = title,
            Type = $"https://httpstatuses.io/{status}",
            Instance = httpContext.Request.Path
        };

        if (errors is not null)
        {
            problemDetails.Extensions["errors"] = errors;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }

    private static (int Status, string Title, IDictionary<string, string[]>? Errors) Map(Exception exception) =>
        exception switch
        {
            M2K.Application.Common.Exceptions.ValidationException appValidation => (
                StatusCodes.Status400BadRequest,
                "Uma ou mais falhas de validação ocorreram.",
                appValidation.Errors),

            FluentValidation.ValidationException validation => (
                StatusCodes.Status400BadRequest,
                "Uma ou mais falhas de validação ocorreram.",
                validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())),

            M2K.Domain.Exceptions.DomainException domainEx => (
                StatusCodes.Status400BadRequest,
                domainEx.Message,
                null),

            InvalidOperationException invalidOp => (
                StatusCodes.Status400BadRequest,
                invalidOp.Message,
                null),

            M2K.Application.Common.Exceptions.NotFoundException notFound => (
                StatusCodes.Status404NotFound,
                notFound.Message,
                null),

            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Recurso não encontrado.",
                null),

            M2K.Application.Common.Exceptions.ForbiddenException forbidden => (
                StatusCodes.Status403Forbidden,
                forbidden.Message,
                null),

            M2K.Application.Common.Exceptions.TenantMismatchException tenantMismatch => (
                StatusCodes.Status403Forbidden,
                tenantMismatch.Message,
                null),

            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Não autorizado.",
                null),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Ocorreu um erro interno inesperado.",
                null)
        };
}
