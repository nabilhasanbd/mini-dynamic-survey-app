using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SurveyApp.Api.Models;
using SurveyApp.Application.Common.Exceptions;
using ValidationException = SurveyApp.Application.Common.Exceptions.ValidationException;

namespace SurveyApp.Api.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            await HandleExceptionAsync(context, exception);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, response) = Map(exception, context);

        if (statusCode >= (int)HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning(exception, "Handled request exception ({StatusCode}): {Message}", statusCode, exception.Message);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    private (int StatusCode, ApiErrorResponse Response) Map(Exception exception, HttpContext context)
    {
        var traceId = context.TraceIdentifier;

        return exception switch
        {
            ValidationException validationException => (
                StatusCodes.Status400BadRequest,
                new ApiErrorResponse
                {
                    Message = validationException.Message,
                    Errors = validationException.Errors.SelectMany(kv => kv.Value).ToArray(),
                    TraceId = traceId
                }),
            BadRequestException badRequestException => (
                StatusCodes.Status400BadRequest,
                new ApiErrorResponse { Message = badRequestException.Message, TraceId = traceId }),
            UnauthorizedException unauthorizedException => (
                StatusCodes.Status401Unauthorized,
                new ApiErrorResponse { Message = unauthorizedException.Message, TraceId = traceId }),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                new ApiErrorResponse { Message = "Unauthorized.", TraceId = traceId }),
            NotFoundException notFoundException => (
                StatusCodes.Status404NotFound,
                new ApiErrorResponse { Message = notFoundException.Message, TraceId = traceId }),
            ConflictException conflictException => (
                StatusCodes.Status409Conflict,
                new ApiErrorResponse { Message = conflictException.Message, TraceId = traceId }),
            _ => (
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Message = _environment.IsDevelopment()
                        ? exception.Message
                        : "An unexpected error occurred.",
                    TraceId = traceId
                })
        };
    }
}
