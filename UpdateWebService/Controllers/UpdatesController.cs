using Microsoft.AspNetCore.Mvc;
using Updater.Vertrag;

namespace UpdateWebService.Controllers;

[ApiController]
[Route(UpdateRouten.Basis)]
public sealed class UpdatesController(IUpdateService updateService, IUpdateVerwaltung verwaltung) : ControllerBase
{
    [HttpGet(UpdateRouten.Updates)]
    [ProducesResponseType<UpdateInfo>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Updates(string app, [FromQuery(Name = UpdateRouten.InstallierteVersion)] string installierteVersion, CancellationToken ct)
    {
        var update = await updateService.PruefeAufUpdateAsync(app, installierteVersion, ct);
        if (update is null)
            return NoContent();

        return Ok(update);
    }

    [HttpGet(UpdateRouten.Versionen)]
    [ProducesResponseType<IReadOnlyList<UpdateInfo>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<UpdateInfo>> Versionen(string app, CancellationToken ct)
        => updateService.VersionenAsync(app, ct);

    [HttpGet(UpdateRouten.Paket)]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, "application/octet-stream")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Paket(string app, string version, CancellationToken ct)
    {
        var paket = await updateService.PaketAsync(app, version, ct);
        if (paket is null)
            return NotFound();

        return File(paket, "application/octet-stream");
    }

    [HttpPost(UpdateRouten.Aktualisieren)]
    [ProducesResponseType<IReadOnlyList<UpdateInfo>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Aktualisieren(string app, CancellationToken ct)
    {
        var versionen = await verwaltung.AktualisierenAsync(app, ct);
        if (versionen is null)
            return NotFound();

        return Ok(versionen);
    }
}
