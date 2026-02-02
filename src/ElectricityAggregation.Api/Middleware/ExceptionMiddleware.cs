using System.Net;
using System.Text.Json;

namespace ElectricityAggregation.Api.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            //client disconnected, not an error
            _logger.LogDebug("Request cancelled by client");
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var (statusCode, errorType) = ex switch
        {
            ArgumentException => (HttpStatusCode.BadRequest, "validation_error"),
            KeyNotFoundException => (HttpStatusCode.NotFound, "not_found"),
            InvalidOperationException => (HttpStatusCode.BadRequest, "invalid_operation"),
            HttpRequestException => (HttpStatusCode.BadGateway, "upstream_error"),
            TimeoutException => (HttpStatusCode.GatewayTimeout, "timeout"),
            _ => (HttpStatusCode.InternalServerError, "server_error")
        };

        _logger.LogError(ex, "Unhandled exception occurred. TraceId: {TraceId}, Path: {Path}, Type: {ExceptionType}",
            context.TraceIdentifier, context.Request.Path, ex.GetType().Name);

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = new
        {
            error = errorType,
            message = _env.IsDevelopment() ? ex.Message : GetPublicMessage(statusCode),
            traceId = context.TraceIdentifier
        };

        var json = JsonSerializer.Serialize(response, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }

    private static string GetPublicMessage(HttpStatusCode code) => code switch
    {
        HttpStatusCode.BadRequest => "Invalid request",
        HttpStatusCode.NotFound => "Resource not found",
        HttpStatusCode.BadGateway => "External service unavailable",
        HttpStatusCode.GatewayTimeout => "Request timed out",
        _ => "An unexpected error occurred"
    };
}
