using UpdateWebService.Adapter.Dateisystem;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;
using UpdateWebServiceTests.Anwendung;

namespace UpdateWebServiceTests.Adapter.Dateisystem;

public sealed class FilesystemUpdateStorageVertragTests : UpdateStorageVertragTests, IDisposable
{
    private readonly Testverzeichnis _verzeichnis = new();

    protected override async Task<IUpdateStorage> ErzeugeAsync(params (string Version, byte[] Inhalt)[] versionen)
    {
        foreach (var (version, inhalt) in versionen) _verzeichnis.Erstelle(version, $"{App}.exe", inhalt);
        var storage = new FilesystemUpdateStorage(new DateisystemOptionen { Apps = [new(App, _verzeichnis.Pfad, $"{App}.exe")] });
        await storage.EinlesenAsync();
        return storage;
    }

    public void Dispose() => _verzeichnis.Dispose();
}

public sealed class FilesystemUpdateStorageTests : IDisposable
{
    private const string App = "SampleApplication";
    private const string Datei = "SampleApplication.exe";
    private readonly Testverzeichnis _verzeichnis = new();

    private FilesystemUpdateStorage Storage()
        => new(new DateisystemOptionen { Apps = [new(App, _verzeichnis.Pfad, Datei)] });

    private async Task<FilesystemUpdateStorage> EingelesenerStorageAsync()
    {
        var storage = Storage();
        await storage.EinlesenAsync();
        return storage;
    }

    private async Task<IEnumerable<string>> VersionenAsync(IUpdateStorage storage, string app = App)
        => (await storage.VersionenAsync(app)).Select(p => p.Version.ToString()).Order();

    public void Dispose() => _verzeichnis.Dispose();

    [Fact, Trait("Annahme", "A16")]
    public async Task Einlesen_schreibt_den_Index_als_JSON()
    {
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        await EingelesenerStorageAsync();

        var index = await File.ReadAllTextAsync(Path.Combine(_verzeichnis.Pfad, "versionen.json"));
        Assert.Contains("2.0.577.98", index);
    }

    [Fact, Trait("Annahme", "A16")]
    public async Task Liest_den_gespeicherten_Index_ohne_neu_einzulesen()
    {
        _verzeichnis.Erstelle("1.0.172.5", Datei, [1]);
        await EingelesenerStorageAsync();
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        Assert.Equal(["1.0.172.5"], await VersionenAsync(Storage()));
    }

    [Fact, Trait("Vertrag", "VS5")]
    public async Task Aktualisieren_liest_neue_Versionsordner_ein()
    {
        _verzeichnis.Erstelle("1.0.172.5", Datei, [1]);
        var storage = await EingelesenerStorageAsync();
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        await storage.AktualisierenAsync(App);

        Assert.Equal(["1.0.172.5", "2.0.577.98"], await VersionenAsync(Storage()));
    }

    [Fact, Trait("Annahme", "A21")]
    public async Task Liefert_ohne_Index_eine_leere_Liste()
    {
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        Assert.Empty(await Storage().VersionenAsync(App));
    }

    [Fact, Trait("Annahme", "A17")]
    public async Task Ueberspringt_Ordner_mit_ungueltigem_Namen()
    {
        _verzeichnis.Erstelle("neu", Datei, [1]);
        _verzeichnis.Erstelle("01.2", Datei, [1]);
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        Assert.Equal(["2.0.577.98"], await VersionenAsync(await EingelesenerStorageAsync()));
    }

    [Fact, Trait("Annahme", "A18")]
    public async Task Ueberspringt_Ordner_ohne_Paketdatei()
    {
        _verzeichnis.Erstelle("1.0.172.5", "Andere.exe", [1]);
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        Assert.Equal(["2.0.577.98"], await VersionenAsync(await EingelesenerStorageAsync()));
    }

    [Fact, Trait("Annahme", "A19")]
    public async Task Liefert_nichts_fuer_App_ausserhalb_der_Liste()
    {
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);
        var storage = await EingelesenerStorageAsync();

        Assert.Empty(await storage.VersionenAsync($"../{App}"));
        Assert.Null(await storage.PaketAsync($"../{App}", Versionsnummer.Parse("2.0.577.98")));
    }

    [Fact, Trait("Annahme", "A20")]
    public async Task Findet_die_App_ohne_Unterscheidung_von_Gross_und_Kleinschreibung()
    {
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        Assert.Equal(["2.0.577.98"], await VersionenAsync(await EingelesenerStorageAsync(), "sampleapplication"));
    }

    [Fact, Trait("Annahme", "A22")]
    public async Task Speichert_den_Hash_als_Hex_in_Kleinbuchstaben()
    {
        _verzeichnis.Erstelle("2.0.577.98", Datei, [1, 2, 3]);

        var paket = Assert.Single(await (await EingelesenerStorageAsync()).VersionenAsync(App));

        Assert.Matches("^[0-9a-f]{64}$", paket.Sha256);
    }

    [Fact, Trait("Annahme", "A23")]
    public async Task Einlesen_scheitert_bei_fehlendem_Basispfad()
    {
        var storage = new FilesystemUpdateStorage(new DateisystemOptionen
        {
            Apps = [new(App, Path.Combine(_verzeichnis.Pfad, "fehlt"), Datei)]
        });

        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => storage.EinlesenAsync());
    }
}
