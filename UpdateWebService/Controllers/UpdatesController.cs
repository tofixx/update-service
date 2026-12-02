using Microsoft.AspNetCore.Mvc;
using UpdateWebService.Services;

namespace UpdateWebService.Controllers;

// [ApiController] answers 400 when the version is missing or no valid Version.
[ApiController]
[Route("api/apps/{app}")]
public class UpdatesController : ControllerBase
{
    private readonly IUpdateService _updateService;

    public UpdatesController(IUpdateService updateService)
    {
        _updateService = updateService;
    }

    [HttpGet("updates")]
    public async Task<IActionResult> FindNewerVersion(string app, Version currentVersion)
    {
        var newer = await _updateService.FindNewerVersionAsync(app, currentVersion);
        if (newer == null)
            return NoContent();

        var update = new { version = newer.ToString() };
        return Ok(update);
    }

    [HttpGet("versions/{version}/file")]
    public async Task<IActionResult> DownloadAppFile(string app, Version version)
    {
        var fileStream = await _updateService.GetFileStreamAsync(app, version);
        if (fileStream == null)
            return NotFound();

        return File(fileStream, "application/octet-stream");
    }
}
