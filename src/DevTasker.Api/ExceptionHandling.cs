
using DevTasker.Application;

using Microsoft.AspNetCore.Diagnostics;

namespace DevTasker.Api;

public class ExceptionHandling : IExceptionHandler
{
    public ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is TaskNotFoundException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status404NotFound;

            return ValueTask.FromResult(true);
        }

        if (exception is UserNotFoundException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status422UnprocessableEntity;

            return ValueTask.FromResult(true);
        }

        if (exception is EmailAlreadyExistsException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

            return ValueTask.FromResult(true);
        }

        if (exception is InvalidCredentialsException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status401Unauthorized;

            return ValueTask.FromResult(true);
        }

        return ValueTask.FromResult(false);
    }
}
