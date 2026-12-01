using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace UpdateWebService.Fehler;

public sealed class FehlerZuProblemDetails(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception fehler, CancellationToken ct)
    {
        if (fehler is not ArgumentException) return false;

        http.Response.StatusCode = StatusCodes.Status400BadRequest;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = fehler,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Ungültige Anfrage",
                Detail = fehler.Message
            }
        });
    }
}

public static class FehlerRegistrierung
{
    public static IServiceCollection AddFehlerbehandlung(this IServiceCollection services)
        => services.AddProblemDetails().AddExceptionHandler<FehlerZuProblemDetails>();
}
