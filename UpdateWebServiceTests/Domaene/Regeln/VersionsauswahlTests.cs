using UpdateWebService.Kern.Domaene.Regeln;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Domaene.Regeln;

public class VersionsauswahlTests
{
    private static Paketversion V(string v) => new(Version.Parse(v), Groesse: 546304, Sha256: "x");

    [Fact]
    public void Liefert_die_hoechste_Version_ueber_der_installierten()
    {
        var alle = new[] { V("1.0.172.5"), V("2.0.577.98"), V("2.0.577.96") };

        var neueste = Versionsauswahl.NeuesteNach(alle, Version.Parse("1.2.352.32"));

        Assert.Equal(Version.Parse("2.0.577.98"), neueste?.Version);
    }

    [Fact]
    public void Liefert_nichts_wenn_die_installierte_Version_die_neueste_ist()
    {
        var alle = new[] { V("1.0.172.5"), V("2.0.577.98") };

        var neueste = Versionsauswahl.NeuesteNach(alle, Version.Parse("2.0.577.98"));

        Assert.Null(neueste);
    }

    [Fact]
    public void Liefert_nichts_ohne_Versionen()
        => Assert.Null(Versionsauswahl.NeuesteNach([], Version.Parse("1.0")));

    [Fact, Trait("Annahme", "A1")]
    public void Vergleicht_numerisch_nicht_als_Text()
        => Assert.Equal(Version.Parse("1.10"), Versionsauswahl.NeuesteNach([V("1.9"), V("1.10")], Version.Parse("1.0"))?.Version);

    [Fact, Trait("Annahme", "A4")]
    public void Haelt_mehr_Teile_fuer_neuer()
        => Assert.Equal(Version.Parse("1.0.0"), Versionsauswahl.NeuesteNach([V("1.0.0")], Version.Parse("1.0"))?.Version);
}
