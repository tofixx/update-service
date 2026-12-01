using Microsoft.AspNetCore.Mvc;
using Updater.Vertrag;

namespace UpdateWebService.Controllers;

[ApiController]
[Route("api/apps/{app}")]
public sealed class UpdatesController(IUpdateService updateService) : ControllerBase
{
    [HttpGet("updates")]
    [ProducesResponseType<UpdateInfo>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Updates(string app, [FromQuery] string currentVersion, CancellationToken ct)
    {
        var update = await updateService.PruefeAufUpdateAsync(app, currentVersion, ct);
        if (update is null)
            return NoContent();

        return Ok(update);
    }

    [HttpGet("versions")]
    [ProducesResponseType<IReadOnlyList<UpdateInfo>>(StatusCodes.Status200OK)]
    public Task<IReadOnlyList<UpdateInfo>> Versionen(string app, CancellationToken ct)
        => updateService.VersionenAsync(app, ct);

    [HttpGet("versions/{version}/package")]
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
}
