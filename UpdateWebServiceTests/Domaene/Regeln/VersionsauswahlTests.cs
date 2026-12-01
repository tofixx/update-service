using UpdateWebService.Kern.Domaene.Regeln;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Domaene.Regeln;

public class VersionsauswahlTests
{
    private static Paketversion V(string v) => new(Versionsnummer.Parse(v), Groesse: 546304, Sha256: "x");

    [Fact]
    public void Liefert_die_hoechste_Version_ueber_der_installierten()
    {
        var alle = new[] { V("1.0.172.5"), V("2.0.577.98"), V("2.0.577.96") };

        var neueste = Versionsauswahl.NeuesteNach(alle, Versionsnummer.Parse("1.2.352.32"));

        Assert.Equal(Versionsnummer.Parse("2.0.577.98"), neueste?.Version);
    }

    [Fact]
    public void Liefert_nichts_wenn_die_installierte_Version_die_neueste_ist()
    {
        var alle = new[] { V("1.0.172.5"), V("2.0.577.98") };

        var neueste = Versionsauswahl.NeuesteNach(alle, Versionsnummer.Parse("2.0.577.98"));

        Assert.Null(neueste);
    }

    [Fact]
    public void Liefert_nichts_ohne_Versionen()
        => Assert.Null(Versionsauswahl.NeuesteNach([], Versionsnummer.Parse("1.0")));
}
