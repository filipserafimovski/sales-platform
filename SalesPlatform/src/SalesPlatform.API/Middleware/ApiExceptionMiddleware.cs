using System.ComponentModel.DataAnnotations;
using SalesPlatform.Application.Exceptions;

namespace SalesPlatform.API.Middleware;

public class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task Invoke(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(
                ex,
                "Error occurred while processing {Method} {Path}",
                context.Request.Method,
                context.Request.Path
            );

            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        int statusCode;
        object response;

        switch (exception)
        {
            case BusinessRuleException:
            case InvalidOperationException:
            case ArgumentException:
            case ValidationException:
            case ContactAlreadyBlockedException:
                statusCode = StatusCodes.Status400BadRequest;
                response = new { error = exception.Message };
                break;

            case UnauthorizedAccessException:
                statusCode = StatusCodes.Status401Unauthorized;
                response = new { error = exception.Message };
                break;

            case ForbiddenException:
                statusCode = StatusCodes.Status403Forbidden;
                response = new { error = exception.Message };
                break;

            case NotFoundException:
                statusCode = StatusCodes.Status404NotFound;
                response = new { error = exception.Message };
                break;

            default:
                statusCode = StatusCodes.Status500InternalServerError;
                response = new { error = "An unexpected error occurred." };
                break;
        }

        context.Response.StatusCode = statusCode;
        await context.Response.WriteAsJsonAsync(response);
    }
}
