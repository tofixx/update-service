using System.Text.Json;

namespace Bootloader;

public sealed record Einstellungen(string Server, string App, string Datei, string Installationsordner)
{
    private const string Dateiname = "bootloader.json";

    public static Einstellungen Laden(string bootloaderOrdner)
    {
        var pfad = Path.Combine(bootloaderOrdner, Dateiname);
        var gelesen = File.Exists(pfad)
            ? JsonSerializer.Deserialize<Werte>(File.ReadAllText(pfad), new JsonSerializerOptions(JsonSerializerDefaults.Web))
            : null;

        return new Einstellungen(
            gelesen?.Server ?? "http://localhost:5150",
            gelesen?.App ?? "SampleApplication",
            gelesen?.Datei ?? "SampleApplication.exe",
            Path.GetFullPath(gelesen?.Installationsordner ?? "SampleApplication", bootloaderOrdner));
    }

    private sealed record Werte(string? Server, string? App, string? Datei, string? Installationsordner);
}
