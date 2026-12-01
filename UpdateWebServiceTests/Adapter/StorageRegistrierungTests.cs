using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using UpdateWebService.Adapter;
using UpdateWebService.Adapter.Datenbank;
using UpdateWebService.Adapter.Dateisystem;
using UpdateWebService.Kern.Anwendung;
using UpdateWebServiceTests.Adapter.Dateisystem;

namespace UpdateWebServiceTests.Adapter;

public sealed class StorageRegistrierungTests : IDisposable
{
    private readonly Testverzeichnis _verzeichnis = new();

    public void Dispose() => _verzeichnis.Dispose();

    private ServiceProvider Dienste(params (string Schluessel, string Wert)[] werte)
    {
        var konfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(werte.Select(w => new KeyValuePair<string, string?>(w.Schluessel, w.Wert)))
            .Build();
        return new ServiceCollection().AddUpdateStorage(konfiguration).BuildServiceProvider();
    }

    private ServiceProvider DateisystemDienste(bool beimStartEinlesen) => Dienste(
        ("UpdateStorage:Provider", "Filesystem"),
        ("UpdateStorage:Dateisystem:BeimStartEinlesen", beimStartEinlesen.ToString()),
        ("UpdateStorage:Dateisystem:Apps:0:Name", "SampleApplication"),
        ("UpdateStorage:Dateisystem:Apps:0:Basispfad", _verzeichnis.Pfad),
        ("UpdateStorage:Dateisystem:Apps:0:Datei", "SampleApplication.exe"));

    private static async Task StarteAsync(IServiceProvider dienste)
    {
        foreach (var dienst in dienste.GetServices<IHostedService>()) await dienst.StartAsync(CancellationToken.None);
    }

    [Fact, Trait("Vertrag", "VD2")]
    public void Waehlt_den_Dateisystemspeicher()
        => Assert.IsType<FilesystemUpdateStorage>(DateisystemDienste(false).GetRequiredService<IUpdateStorage>());

    [Fact, Trait("Annahme", "A9")]
    public void Waehlt_das_Datenbankgeruest()
        => Assert.IsType<DatabaseUpdateStorage>(Dienste(("UpdateStorage:Provider", "Database")).GetRequiredService<IUpdateStorage>());

    [Theory, Trait("Annahme", "A8")]
    [InlineData("Cloud")]
    [InlineData("")]
    public void Wirft_bei_unbekanntem_Speicher(string provider)
        => Assert.Throws<InvalidOperationException>(() => Dienste(("UpdateStorage:Provider", provider)));

    [Fact, Trait("Annahme", "A8")]
    public void Wirft_ohne_Speicherangabe()
        => Assert.Throws<InvalidOperationException>(() => Dienste());

    [Fact, Trait("Annahme", "A18")]
    public void Liest_die_Apps_aus_der_Konfiguration()
    {
        var app = Assert.Single(DateisystemDienste(false).GetRequiredService<DateisystemOptionen>().Apps);

        Assert.Equal(new DateisystemApp("SampleApplication", _verzeichnis.Pfad, "SampleApplication.exe"), app);
    }

    [Fact, Trait("Annahme", "A16")]
    public async Task Liest_beim_Start_ein_wenn_der_Schalter_an_ist()
    {
        _verzeichnis.Erstelle("2.0.577.98", "SampleApplication.exe", [1, 2, 3]);
        var dienste = DateisystemDienste(true);

        await StarteAsync(dienste);

        Assert.Single(await dienste.GetRequiredService<IUpdateStorage>().VersionenAsync("SampleApplication"));
    }

    [Fact, Trait("Annahme", "A21")]
    public async Task Liest_beim_Start_nicht_ein_wenn_der_Schalter_aus_ist()
    {
        _verzeichnis.Erstelle("2.0.577.98", "SampleApplication.exe", [1, 2, 3]);
        var dienste = DateisystemDienste(false);

        await StarteAsync(dienste);

        Assert.Empty(await dienste.GetRequiredService<IUpdateStorage>().VersionenAsync("SampleApplication"));
    }
}
