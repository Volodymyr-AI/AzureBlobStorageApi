using Azure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AzureBlobStorage.Api;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        => _logger = logger;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        var (status, title) = exception switch
        {
            RequestFailedException rfe => (
                rfe.Status > 0 ? rfe.Status : StatusCodes.Status503ServiceUnavailable,
                rfe.ErrorCode ?? "AzureStorageError"),
            InvalidOperationException  => (StatusCodes.Status400BadRequest,  "InvalidOperation"),
            ArgumentException          => (StatusCodes.Status400BadRequest,  "BadRequest"),
            _                          => (StatusCodes.Status500InternalServerError, "InternalServerError")
        };

        var problem = new ProblemDetails
        {
            Status = status,
            Title  = title,
            Detail = exception.Message,
            Instance = httpContext.Request.Path
        };

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
        return true;
    }
}
