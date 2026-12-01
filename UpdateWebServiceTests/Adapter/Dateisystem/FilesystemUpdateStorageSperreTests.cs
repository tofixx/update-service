using UpdateWebService.Adapter.Dateisystem;
using UpdateWebService.Kern.Anwendung;

namespace UpdateWebServiceTests.Adapter.Dateisystem;

public sealed class FilesystemUpdateStorageSperreTests : IDisposable
{
    private const string App = "SampleApplication";
    private const string Datei = "SampleApplication.exe";
    private readonly Testverzeichnis _verzeichnis = new();

    private FilesystemUpdateStorage Storage(string? basispfad = null)
        => new(new DateisystemOptionen { Apps = [new(App, basispfad ?? _verzeichnis.Pfad, Datei)] });

    public void Dispose() => _verzeichnis.Dispose();

    [Fact, Trait("Issue", "I4")]
    public async Task Wirft_wenn_bereits_eine_Aktualisierung_laeuft()
    {
        _verzeichnis.Erstelle("1.0", Datei, [1]);
        var storage = Storage();

        await storage.AktualisierungsSperre.WaitAsync();
        try
        {
            await Assert.ThrowsAsync<AktualisierungLaeuftFehler>(() => storage.AktualisierenAsync(App));
        }
        finally
        {
            storage.AktualisierungsSperre.Release();
        }
    }

    [Fact, Trait("Issue", "I4")]
    public async Task Gibt_die_Sperre_nach_einem_Fehler_wieder_frei()
    {
        var basispfad = Path.Combine(_verzeichnis.Pfad, "spaeter");
        var storage = Storage(basispfad);

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => storage.AktualisierenAsync(App));
        Directory.CreateDirectory(basispfad);

        Assert.True(await storage.AktualisierenAsync(App));
    }

    [Fact, Trait("Issue", "I4")]
    public async Task Liest_waehrend_Aktualisierungen_fehlerfrei_und_vollstaendig()
    {
        for (var i = 1; i <= 20; i++) _verzeichnis.Erstelle($"1.{i}", Datei, [(byte)i]);
        var storage = Storage();
        await storage.EinlesenAsync();

        using var ende = new CancellationTokenSource();
        var lesen = Task.Run(async () =>
        {
            var gelesen = 0;
            while (!ende.IsCancellationRequested)
            {
                Assert.Equal(20, (await storage.VersionenAsync(App)).Count);
                gelesen++;
            }
            return gelesen;
        });

        for (var i = 0; i < 20; i++) await storage.AktualisierenAsync(App);
        ende.Cancel();

        Assert.True(await lesen > 0);
    }

    [Fact, Trait("Issue", "I4")]
    public async Task Laesst_keine_temporaere_Datei_liegen()
    {
        _verzeichnis.Erstelle("1.0", Datei, [1]);

        await Storage().AktualisierenAsync(App);

        Assert.Empty(Directory.GetFiles(_verzeichnis.Pfad, "*.tmp"));
    }
}
