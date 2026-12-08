
using Restaurant.Application.Common;
using Restaurant.Web.Extensions;

namespace Restaurant.Web.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<ExceptionHandlingMiddleware> logger,
        IHostEnvironment env)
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
        catch (NotFoundException ex) when (!context.Response.HasStarted)
        {
            _logger.LogWarning(
                ex,
                "Resource not found: {Path}",
                context.Request.Path);

            await WriteErrorAsync(
                context,
                StatusCodes.Status404NotFound,
                ex.Message);
        }
        catch (OperationCanceledException)
            when (context.RequestAborted.IsCancellationRequested)
        {
            // العميل ألغى الطلب
        }
        catch (BadHttpRequestException ex)
            when (!context.Response.HasStarted)
        {
            // طلب أكبر من الحد أو تالف
            _logger.LogWarning(
                ex,
                "Bad request on {Path}",
                context.Request.Path);

            await WriteErrorAsync(
                context,
                ex.StatusCode,
                "That request was too large or couldn't be read.");
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            _logger.LogError(
                ex,
                "Unhandled exception on {Method} {Path}",
                context.Request.Method,
                context.Request.Path);

            if (_env.IsDevelopment())
                throw;

            await WriteErrorAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Something went wrong on our side. Please try again.");
        }
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int statusCode,
        string message)
    {
        context.Response.Clear();
        context.Response.StatusCode = statusCode;

        // AJAX: إرجاع JSON
        if (context.Request.IsAjax())
        {
            await context.Response.WriteAsJsonAsync(new
            {
                success = false,
                message
            });
        }

        // الطلبات العادية:
        // UseStatusCodePagesWithReExecute يتولى عرض صفحة الخطأ
    }
}
