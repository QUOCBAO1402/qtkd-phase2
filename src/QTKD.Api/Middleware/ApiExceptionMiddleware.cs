using System.Text.Json;
using QTKD.Api.Exceptions;

namespace QTKD.Api.Middleware;

public class ApiExceptionMiddleware
{
    private readonly RequestDelegate next;
    private readonly ILogger<ApiExceptionMiddleware> logger;

    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
    {
        this.next = next;
        this.logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted) throw;

            (int statusCode, string errorCode, string message, IReadOnlyList<string> errors) = exception switch
            {
                ValidationException ve => (StatusCodes.Status400BadRequest, ve.ErrorCode, ve.Message, ve.Errors),
                ArgumentException ae => (StatusCodes.Status400BadRequest, "VALIDATION_ERROR", ae.Message, new[] { ae.Message }),
                ForbiddenException fe => (StatusCodes.Status403Forbidden, fe.ErrorCode, fe.Message, Array.Empty<string>()),
                NotFoundException nfe => (StatusCodes.Status404NotFound, nfe.ErrorCode, nfe.Message, Array.Empty<string>()),
                KeyNotFoundException knfe => (StatusCodes.Status404NotFound, "NOT_FOUND", knfe.Message, Array.Empty<string>()),
                ConflictException ce => (StatusCodes.Status409Conflict, ce.ErrorCode, ce.Message, Array.Empty<string>()),
                InvalidOperationException ioe => (StatusCodes.Status409Conflict, "CONFLICT", ioe.Message, Array.Empty<string>()),
                _ => (StatusCodes.Status500InternalServerError, "INTERNAL_SERVER_ERROR",
                    "Máy chủ gặp lỗi khi xử lý yêu cầu. Vui lòng thử lại sau.", Array.Empty<string>())
            };

            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "Lỗi chưa được xử lý khi gọi API QTKD.");
            }

            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json; charset=utf-8";

            string payload = JsonSerializer.Serialize(new
            {
                statusCode,
                errorCode,
                message,
                errors
            }, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            await context.Response.WriteAsync(payload);
        }
    }
}
