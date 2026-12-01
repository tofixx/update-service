using Bootloader;

namespace BootloaderTests;

public sealed class EinstellungenTests : IDisposable
{
    private readonly string _ordner = Directory.CreateTempSubdirectory("bootloader-tests-").FullName;

    public void Dispose() => Directory.Delete(_ordner, recursive: true);

    [Fact, Trait("Annahme", "A26")]
    public void Nimmt_Standardwerte_ohne_Einstellungsdatei()
        => Assert.Equal(
            new Einstellungen("http://localhost:5150", "SampleApplication", "SampleApplication.exe", Path.Combine(_ordner, "SampleApplication")),
            Einstellungen.Laden(_ordner));

    [Fact, Trait("Annahme", "A26")]
    public void Ueberschreibt_Standardwerte_aus_bootloader_json()
    {
        File.WriteAllText(Path.Combine(_ordner, "bootloader.json"), """{ "server": "http://server:8080", "app": "Andere" }""");

        var einstellungen = Einstellungen.Laden(_ordner);

        Assert.Equal("http://server:8080", einstellungen.Server);
        Assert.Equal("Andere", einstellungen.App);
        Assert.Equal("SampleApplication.exe", einstellungen.Datei);
    }

    [Fact, Trait("Annahme", "A25")]
    public void Liest_einen_relativen_Installationsordner_relativ_zum_Bootloader()
    {
        File.WriteAllText(Path.Combine(_ordner, "bootloader.json"), """{ "installationsordner": "apps" }""");

        Assert.Equal(Path.Combine(_ordner, "apps"), Einstellungen.Laden(_ordner).Installationsordner);
    }
}
