using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RoomBooking.SharedKernel;

namespace RoomBooking.Api.Infrastructure;

/// <summary>
/// Modulların atdığı biznes xətalarını RFC 9457 ProblemDetails cavabına çevirir.
/// Gözlənilməz xətalar 500 qaytarır və detal istifadəçiyə göstərilmir.
/// </summary>
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails, ILogger<DomainExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, code, title) = exception switch
        {
            ValidationException e => (StatusCodes.Status400BadRequest, e.Code, e.Message),
            UnauthorizedException e => (StatusCodes.Status401Unauthorized, e.Code, e.Message),
            ForbiddenException e => (StatusCodes.Status403Forbidden, e.Code, e.Message),
            NotFoundException e => (StatusCodes.Status404NotFound, e.Code, e.Message),
            ConflictException e => (StatusCodes.Status409Conflict, e.Code, e.Message),
            BadHttpRequestException => (StatusCodes.Status400BadRequest, "request.malformed", "Sorğunun formatı düzgün deyil."),
            _ => (StatusCodes.Status500InternalServerError, "server.error", "Gözlənilməz xəta baş verdi."),
        };

        if (status == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception");
        }
        else
        {
            logger.LogInformation("Request rejected with {StatusCode} {ErrorCode}", status, code);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Extensions = { ["code"] = code },
            },
        });
    }
}
