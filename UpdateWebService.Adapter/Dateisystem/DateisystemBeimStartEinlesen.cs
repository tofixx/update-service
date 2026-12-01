using Microsoft.Extensions.Hosting;

namespace UpdateWebService.Adapter.Dateisystem;

internal sealed class DateisystemBeimStartEinlesen(DateisystemOptionen optionen, FilesystemUpdateStorage storage) : IHostedService
{
    public Task StartAsync(CancellationToken ct) => optionen.BeimStartEinlesen ? storage.EinlesenAsync(ct) : Task.CompletedTask;

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
