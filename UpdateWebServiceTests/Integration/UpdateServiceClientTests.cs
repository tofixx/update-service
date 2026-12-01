using Updater.Client;

namespace UpdateWebServiceTests.Integration;

[Trait("Kategorie", "Integration")]
public sealed class UpdateServiceClientTests(UpdateWebServiceFactory factory) : IClassFixture<UpdateWebServiceFactory>
{
    private const string App = UpdateWebServiceFactory.App;
    private readonly UpdateServiceClient _client = new(factory.CreateClient());

    [Fact, Trait("Vertrag", "VS1")]
    public async Task Liefert_das_Update_ueber_HTTP()
    {
        var update = await _client.PruefeAufUpdateAsync(App, "1.0.172.5");

        Assert.Equal("2.0.577.98", update?.Version);
        Assert.Equal(3, update?.Groesse);
    }

    [Fact, Trait("Vertrag", "VS1")]
    public async Task Liefert_null_wenn_die_installierte_Version_aktuell_ist()
        => Assert.Null(await _client.PruefeAufUpdateAsync(App, "2.0.577.98"));

    [Fact, Trait("Annahme", "A13")]
    public async Task Wirft_ArgumentException_bei_ungueltiger_Version()
    {
        var fehler = await Assert.ThrowsAsync<ArgumentException>(() => _client.PruefeAufUpdateAsync(App, "01.2"));

        Assert.Contains("01.2", fehler.Message);
    }

    [Fact, Trait("Vertrag", "VS2")]
    public async Task Liefert_alle_Versionen_ueber_HTTP()
        => Assert.Equal(["1.0.172.5", "2.0.577.96", "2.0.577.98"], (await _client.VersionenAsync(App)).Select(v => v.Version));

    [Fact, Trait("Vertrag", "VS3")]
    public async Task Liefert_den_Inhalt_des_Pakets_ueber_HTTP()
    {
        await using var paket = await _client.PaketAsync(App, "2.0.577.98");
        using var gelesen = new MemoryStream();
        await paket!.CopyToAsync(gelesen);

        Assert.Equal([1, 2, 3], gelesen.ToArray());
    }

    [Fact, Trait("Vertrag", "VS3")]
    public async Task Liefert_null_fuer_unbekannte_Version()
        => Assert.Null(await _client.PaketAsync(App, "9.9"));

    [Fact, Trait("Annahme", "A13")]
    public async Task Wirft_ArgumentException_bei_ungueltiger_Paketversion()
        => await Assert.ThrowsAsync<ArgumentException>(() => _client.PaketAsync(App, "abc"));
}
