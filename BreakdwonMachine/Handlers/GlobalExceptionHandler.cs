using System.Diagnostics;
using BreakdwonMachine.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BreakdwonMachine.Handlers;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = Activity.Current?.Id ?? httpContext.TraceIdentifier;

        var (statusCode, title, detail) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Validasi Gagal", exception.Message),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Autentikasi Gagal", exception.Message),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Akses Ditolak", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Data Tidak Ditemukan", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Konflik Data", exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "Kesalahan Server", "Terjadi kesalahan internal yang tidak terduga.")
        };

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception dengan TraceId {TraceId}", traceId);
        }
        else
        {
            logger.LogWarning("Business exception ({StatusCode}) dengan TraceId {TraceId}: {Message}", statusCode, traceId, exception.Message);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };
        problemDetails.Extensions["traceId"] = traceId;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problemDetails,
            Exception = exception
        });
    }
}