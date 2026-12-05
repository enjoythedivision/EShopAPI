using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace EshopAPI.Filters;

public sealed class ApiExceptionFilter(ILogger<ApiExceptionFilter> logger) : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        logger.LogError(context.Exception, "Error handling {Method} {Path}",
            context.HttpContext.Request.Method, context.HttpContext.Request.Path);

        context.Result = new ContentResult
        {
            StatusCode = StatusCodes.Status500InternalServerError,
            ContentType = "text/plain; charset=utf-8",
            Content = "Unable to process the request."
        };
        context.ExceptionHandled = true;
    }
}
