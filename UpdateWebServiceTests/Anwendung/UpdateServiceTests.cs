using System.Security.Cryptography;
using Updater.Vertrag;
using UpdateWebService.Kern.Anwendung;

namespace UpdateWebServiceTests.Anwendung;

public class UpdateServiceTests
{
    private const string App = "SampleApplication";

    private static UpdateService ServiceMitBeispielversionen() => new(new UpdateStorageFake()
        .Mit(App, "2.0.577.98", [1, 2, 3, 4])
        .Mit(App, "1.0.172.5", [1])
        .Mit(App, "2.0.577.96", [1, 2, 3])
        .Mit(App, "1.2.352.32", [1, 2]));

    private static UpdateService ServiceOhneVersionen() => new(new UpdateStorageFake());

    [Fact, Trait("Vertrag", "VS1")]
    public async Task Liefert_die_neueste_Version_ueber_der_installierten()
    {
        var update = await ServiceMitBeispielversionen().PruefeAufUpdateAsync(App, "1.2.352.32");

        Assert.Equal("2.0.577.98", update?.Version);
    }

    [Fact, Trait("Vertrag", "VS1")]
    public async Task Liefert_null_wenn_die_installierte_Version_die_neueste_ist()
        => Assert.Null(await ServiceMitBeispielversionen().PruefeAufUpdateAsync(App, "2.0.577.98"));

    [Fact, Trait("Annahme", "A11")]
    public async Task Liefert_die_neueste_Version_bei_Erstinstallation()
    {
        var update = await ServiceMitBeispielversionen().PruefeAufUpdateAsync(App, "0.0");

        Assert.Equal("2.0.577.98", update?.Version);
    }

    [Theory, Trait("Annahme", "A13")]
    [InlineData("abc")]
    [InlineData("01.2")]
    public async Task Wirft_bei_ungueltiger_installierter_Version(string installiert)
        => await Assert.ThrowsAsync<ArgumentException>(
            () => ServiceMitBeispielversionen().PruefeAufUpdateAsync(App, installiert));

    [Fact, Trait("Annahme", "A15")]
    public async Task Liefert_null_fuer_unbekannte_App()
        => Assert.Null(await ServiceOhneVersionen().PruefeAufUpdateAsync(App, "1.0"));

    [Fact, Trait("Vertrag", "VS2")]
    public async Task Liefert_alle_Versionen_aufsteigend_sortiert()
    {
        var versionen = await ServiceMitBeispielversionen().VersionenAsync(App);

        Assert.Equal(["1.0.172.5", "1.2.352.32", "2.0.577.96", "2.0.577.98"], versionen.Select(v => v.Version));
    }

    [Fact, Trait("Vertrag", "VS2")]
    public async Task Uebersetzt_Version_Groesse_und_Hash_in_UpdateInfo()
    {
        byte[] inhalt = [1, 2, 3];
        var service = new UpdateService(new UpdateStorageFake().Mit(App, "2.0.577.98", inhalt));

        var info = Assert.Single(await service.VersionenAsync(App));

        Assert.Equal(new UpdateInfo("2.0.577.98", 3, Convert.ToHexStringLower(SHA256.HashData(inhalt))), info);
    }

    [Fact, Trait("Annahme", "A15")]
    public async Task Liefert_leere_Liste_fuer_unbekannte_App()
        => Assert.Empty(await ServiceOhneVersionen().VersionenAsync(App));

    [Fact, Trait("Vertrag", "VS3")]
    public async Task Liefert_den_Inhalt_des_Pakets()
    {
        await using var stream = await ServiceMitBeispielversionen().PaketAsync(App, "2.0.577.96");
        using var gelesen = new MemoryStream();
        await stream!.CopyToAsync(gelesen);

        Assert.Equal([1, 2, 3], gelesen.ToArray());
    }

    [Fact, Trait("Vertrag", "VS3")]
    public async Task Liefert_null_fuer_unbekannte_Version()
        => Assert.Null(await ServiceMitBeispielversionen().PaketAsync(App, "9.9"));

    [Fact, Trait("Annahme", "A13")]
    public async Task Wirft_bei_ungueltiger_Version()
        => await Assert.ThrowsAsync<ArgumentException>(
            () => ServiceMitBeispielversionen().PaketAsync(App, "abc"));

    [Fact, Trait("Vertrag", "VS5")]
    public async Task Aktualisieren_liefert_die_Versionen_sortiert()
    {
        var versionen = await ServiceMitBeispielversionen().AktualisierenAsync(App);

        Assert.Equal(["1.0.172.5", "1.2.352.32", "2.0.577.96", "2.0.577.98"], versionen?.Select(v => v.Version));
    }

    [Fact, Trait("Annahme", "A35")]
    public async Task Aktualisieren_liefert_null_fuer_unbekannte_App()
        => Assert.Null(await ServiceOhneVersionen().AktualisierenAsync(App));
}
