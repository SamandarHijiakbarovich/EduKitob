using System.Text.Json;

namespace EduKitob.Api.Middleware;

public class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger,
    IWebHostEnvironment env)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception: {Path}", context.Request.Path);

            context.Response.ContentType = "application/json";
            var (status, message) = ex switch
            {
                UnauthorizedAccessException => (401, "Ruxsat berilmagan"),
                KeyNotFoundException => (404, "Topilmadi"),
                InvalidOperationException => (400, ex.Message),
                ArgumentException => (400, ex.Message),
                _ => (500, "Server ichki xatosi")
            };

            context.Response.StatusCode = status;

            var response = new
            {
                error = message,
                statusCode = status,
                timestamp = DateTime.UtcNow,
                path = context.Request.Path.Value,
                details = env.IsDevelopment() ? new { ex.Message, stack = ex.StackTrace } : null
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response,
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        }
    }
}

public static class GlobalExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
        => app.UseMiddleware<GlobalExceptionMiddleware>();
}
