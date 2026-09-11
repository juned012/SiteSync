using SiteSync.API.Common;
using System.Net;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace SiteSync.API.Middleware;

/// <summary>
/// Global exception handler middleware.
/// Catches all unhandled exceptions and returns consistent API responses.
/// </summary>
public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var statusCode = ex switch
        {
            NotFoundException        => (int)HttpStatusCode.NotFound,
            ForbiddenException       => (int)HttpStatusCode.Forbidden,
            UnauthorizedException    => (int)HttpStatusCode.Unauthorized,
            ConflictException        => (int)HttpStatusCode.Conflict,
            BadRequestException           => (int)HttpStatusCode.BadRequest,
            QuotaExceededException        => 402, // Payment Required — subscription limit hit
            FeatureNotIncludedException   => 402, // Payment Required — plan feature gating
            SubscriptionInactiveException => 402, // Payment Required — plan inactive / expired
            _                             => (int)HttpStatusCode.InternalServerError
        };

        // Log server errors with full details; client errors at warning level
        if (statusCode >= 500)
            _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
        else
            _logger.LogWarning("Client error ({StatusCode}): {Message}", statusCode, ex.Message);

        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.StatusCode = statusCode;

        var response = ApiResponse<string>.Fail(
            statusCode >= 500 ? $"Server error: {ex.Message}" : ex.Message
        );

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

        await context.Response.WriteAsync(json);
    }
}
