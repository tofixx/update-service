using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Updater.Vertrag;
using UpdateWebService.Kern.Anwendung;

namespace UpdateWebService.Fehler;

public sealed class FehlerZuProblemDetails(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception fehler, CancellationToken ct)
    {
        var (status, titel) = fehler switch
        {
            UngueltigeVersionFehler => (StatusCodes.Status400BadRequest, "Ungültige Versionsnummer"),
            AktualisierungLaeuftFehler => (StatusCodes.Status409Conflict, "Aktualisierung läuft bereits"),
            _ => (0, "")
        };

        if (status == 0)
            return false;

        http.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = http,
            Exception = fehler,
            ProblemDetails = new ProblemDetails { Status = status, Title = titel, Detail = fehler.Message }
        });
    }
}

public static class FehlerRegistrierung
{
    public static IServiceCollection AddFehlerbehandlung(this IServiceCollection services)
        => services.AddProblemDetails().AddExceptionHandler<FehlerZuProblemDetails>();
}
