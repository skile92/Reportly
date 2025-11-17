using System.Text.Json;

namespace Reportly.Infrastructure;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task Invoke(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception");
            var message = "An unexpected error occurred.";
            if (ex is DomainErrorException)
            {
                message = ex.Message;
            }

            if (context.Request.Path.StartsWithSegments("/api"))
            {
                context.Response.ContentType = "application/json";
                context.Response.StatusCode = 500;
                
                await context.Response.WriteAsync(JsonSerializer.Serialize(new
                {
                    message = message
                }));
            }
            else
            {
                context.Response.Redirect("/Home/Error?message=" + message);
            }
        }
    }
}