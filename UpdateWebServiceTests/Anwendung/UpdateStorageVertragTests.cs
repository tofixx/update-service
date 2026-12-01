using System.Security.Cryptography;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Anwendung;

public abstract class UpdateStorageVertragTests
{
    protected const string App = "SampleApplication";

    protected abstract Task<IUpdateStorage> ErzeugeAsync(params (string Version, byte[] Inhalt)[] versionen);

    [Fact, Trait("Vertrag", "VD1")]
    public async Task Liefert_jede_gespeicherte_Version_mit_Groesse_und_Hash()
    {
        var alt = new byte[] { 1 };
        var neu = new byte[] { 1, 2, 3 };
        var storage = await ErzeugeAsync(("1.0.172.5", alt), ("2.0.577.98", neu));

        var versionen = (await storage.VersionenAsync(App)).OrderBy(p => p.Version);

        Assert.Equal([Paket("1.0.172.5", alt), Paket("2.0.577.98", neu)], versionen);
    }

    [Fact, Trait("Annahme", "A15")]
    public async Task Liefert_keine_Versionen_fuer_unbekannte_App()
    {
        var storage = await ErzeugeAsync(("1.0.172.5", new byte[] { 1 }));

        Assert.Empty(await storage.VersionenAsync("Unbekannt"));
    }

    [Fact, Trait("Vertrag", "VD1")]
    public async Task Liefert_den_Inhalt_eines_Pakets()
    {
        var inhalt = new byte[] { 1, 2, 3 };
        var storage = await ErzeugeAsync(("1.0.172.5", new byte[] { 9 }), ("2.0.577.98", inhalt));

        await using var paket = await storage.PaketAsync(App, Versionsnummer.Parse("2.0.577.98"));
        using var gelesen = new MemoryStream();
        await paket!.CopyToAsync(gelesen);

        Assert.Equal(inhalt, gelesen.ToArray());
    }

    [Fact, Trait("Vertrag", "VD1")]
    public async Task Liefert_kein_Paket_fuer_unbekannte_Version()
    {
        var storage = await ErzeugeAsync(("1.0.172.5", new byte[] { 1 }));

        Assert.Null(await storage.PaketAsync(App, Versionsnummer.Parse("9.9")));
    }

    [Fact, Trait("Annahme", "A15")]
    public async Task Liefert_kein_Paket_fuer_unbekannte_App()
    {
        var storage = await ErzeugeAsync(("1.0.172.5", new byte[] { 1 }));

        Assert.Null(await storage.PaketAsync("Unbekannt", Versionsnummer.Parse("1.0.172.5")));
    }

    [Fact, Trait("Vertrag", "VS5")]
    public async Task Aktualisieren_meldet_eine_bekannte_App()
    {
        var storage = await ErzeugeAsync(("1.0.172.5", new byte[] { 1 }));

        Assert.True(await storage.AktualisierenAsync(App));
    }

    [Fact, Trait("Annahme", "A35")]
    public async Task Aktualisieren_meldet_eine_unbekannte_App()
    {
        var storage = await ErzeugeAsync(("1.0.172.5", new byte[] { 1 }));

        Assert.False(await storage.AktualisierenAsync("Unbekannt"));
    }

    private static Paketversion Paket(string version, byte[] inhalt)
        => new(Versionsnummer.Parse(version), inhalt.Length, Convert.ToHexStringLower(SHA256.HashData(inhalt)));
}

public sealed class UpdateStorageFakeVertragTests : UpdateStorageVertragTests
{
    protected override Task<IUpdateStorage> ErzeugeAsync(params (string Version, byte[] Inhalt)[] versionen)
    {
        var fake = new UpdateStorageFake();
        foreach (var (version, inhalt) in versionen) fake.Mit(App, version, inhalt);
        return Task.FromResult<IUpdateStorage>(fake);
    }
}
