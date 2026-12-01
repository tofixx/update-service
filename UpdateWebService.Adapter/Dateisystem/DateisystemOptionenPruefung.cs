using Microsoft.Extensions.Options;

namespace UpdateWebService.Adapter.Dateisystem;

internal sealed class DateisystemOptionenPruefung : IValidateOptions<DateisystemOptionen>
{
    public ValidateOptionsResult Validate(string? name, DateisystemOptionen optionen)
    {
        var fehler = new List<string>();

        for (var i = 0; i < optionen.Apps.Count; i++)
        {
            var app = optionen.Apps[i];
            if (string.IsNullOrWhiteSpace(app.Name)) fehler.Add($"UpdateStorage:Dateisystem:Apps:{i}:Name fehlt.");
            if (string.IsNullOrWhiteSpace(app.Basispfad)) fehler.Add($"UpdateStorage:Dateisystem:Apps:{i}:Basispfad fehlt.");
            if (string.IsNullOrWhiteSpace(app.Datei)) fehler.Add($"UpdateStorage:Dateisystem:Apps:{i}:Datei fehlt.");
        }

        fehler.AddRange(optionen.Apps
            .Where(app => !string.IsNullOrWhiteSpace(app.Name))
            .GroupBy(app => app.Name, StringComparer.OrdinalIgnoreCase)
            .Where(gruppe => gruppe.Count() > 1)
            .Select(gruppe => $"App-Name mehrfach konfiguriert: {string.Join(", ", gruppe.Select(app => app.Name))}."));

        return fehler.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(fehler);
    }
}
