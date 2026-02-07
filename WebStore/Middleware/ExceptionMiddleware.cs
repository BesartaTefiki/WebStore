using System.Net;
using System.Text.Json;
using WebStore.Exceptions;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public ExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ServiceException ex)
        {
            // 🔎 TEMP: expose inner exception for debugging
            await WriteError(
                context,
                HttpStatusCode.BadRequest,
                ex.InnerException?.Message ?? ex.Message
            );
        }
        catch (RepositoryException ex)
        {
            await WriteError(
                context,
                HttpStatusCode.InternalServerError,
                ex.InnerException?.Message ?? ex.Message
            );
        }
        catch (Exception ex)
        {
            await WriteError(
                context,
                HttpStatusCode.InternalServerError,
                ex.Message
            );
        }
    }

    private static async Task WriteError(
        HttpContext context,
        HttpStatusCode status,
        string message)
    {
        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";

        var response = new
        {
            status = context.Response.StatusCode,
            error = message,
            timestamp = DateTime.UtcNow
        };

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(response)
        );
    }
}