using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OutletIQ.Application.Common.Exceptions;
using OutletIQ.Domain.Common;

namespace OutletIQ.Api.Common;

/// <summary>
/// Turns exceptions into RFC 7807 ProblemDetails responses. Expected business errors get a
/// clear 4xx status and message; anything unexpected is logged and returned as a generic 500
/// without internal details (no stack traces leak to clients).
/// </summary>
internal sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title, detail) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validation failed", "One or more fields are invalid."),
            BadRequestException e => (StatusCodes.Status400BadRequest, "Request cannot be processed", e.Message),
            UnauthorizedException e => (StatusCodes.Status401Unauthorized, "Not signed in", e.Message),
            ForbiddenException e => (StatusCodes.Status403Forbidden, "Access denied", e.Message),
            NotFoundException e => (StatusCodes.Status404NotFound, "Not found", e.Message),
            ConflictException e => (StatusCodes.Status409Conflict, "Conflict", e.Message),
            DomainException e => (StatusCodes.Status409Conflict, "Business rule violated", e.Message),
            OperationCanceledException when context.RequestAborted.IsCancellationRequested => (499, "Request cancelled", null),
            _ => (StatusCodes.Status500InternalServerError, "Something went wrong", "An unexpected error occurred.")
        };

        if (status >= 500) logger.LogError(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
        else logger.LogInformation("Request failed with {Status}: {Message}", status, exception.Message);

        context.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        if (exception is ValidationException validation)
        {
            problem.Extensions["errors"] = validation.Errors
                .GroupBy(e => ToCamelCase(e.PropertyName))
                .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());
        }

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    private static string ToCamelCase(string name) =>
        string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name[1..];
}
