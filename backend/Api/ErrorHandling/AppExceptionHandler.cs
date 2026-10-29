using ChangeTrace.Api.Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace ChangeTrace.Api.Api.ErrorHandling;

/// <summary>
/// Converte as excecoes dos services em resposta HTTP, no mesmo formato { error } dos controllers.
/// Assim o service avisa o problema sem conhecer HTTP, e todo endpoint responde erro igual.
/// Outras excecoes seguem adiante e viram 500.
/// </summary>
public sealed class AppExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int status;

        if (exception is BusinessException)
        {
            status = StatusCodes.Status400BadRequest;
        }
        else if (exception is NotFoundException)
        {
            status = StatusCodes.Status404NotFound;
        }
        else if (exception is ConflictException)
        {
            status = StatusCodes.Status409Conflict;
        }
        else
        {
            return false;
        }

        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(new { error = exception.Message }, cancellationToken);

        return true;
    }
}
