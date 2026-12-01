using Bootloader;
using Updater.Vertrag;

namespace BootloaderTests;

public class UpdateentscheidungTests
{
    private static readonly UpdateInfo Neu = new("2.0.577.98", 546304, "abc");

    [Fact, Trait("Annahme", "A11")]
    public void Fragt_mit_0_0_ohne_Versionsdatei()
        => Assert.Equal("0.0", Updateentscheidung.ZuPruefendeVersion(versionsdatei: null, appVorhanden: true));

    [Fact, Trait("Annahme", "A27")]
    public void Fragt_mit_0_0_wenn_die_App_fehlt()
        => Assert.Equal("0.0", Updateentscheidung.ZuPruefendeVersion("2.0.577.98", appVorhanden: false));

    [Fact, Trait("Vertrag", "VC1")]
    public void Fragt_mit_der_Version_aus_der_Versionsdatei()
        => Assert.Equal("1.2.352.32", Updateentscheidung.ZuPruefendeVersion(" 1.2.352.32\r\n", appVorhanden: true));

    [Fact, Trait("Vertrag", "VC3")]
    public void Laedt_wenn_der_Server_ein_Update_meldet()
        => Assert.Equal(new Schritt.LadenUndStarten(Neu), Updateentscheidung.Entscheide(new Serverantwort.Update(Neu), appVorhanden: true, appLaeuft: false));

    [Fact, Trait("Vertrag", "VC4")]
    public void Startet_wenn_die_App_aktuell_ist()
        => Assert.IsType<Schritt.Starten>(Updateentscheidung.Entscheide(new Serverantwort.Aktuell(), appVorhanden: true, appLaeuft: false));

    [Fact, Trait("Vertrag", "VC4")]
    public void Bricht_ab_wenn_nichts_installiert_ist_und_der_Server_keine_Version_hat()
        => Assert.IsType<Schritt.Abbrechen>(Updateentscheidung.Entscheide(new Serverantwort.Aktuell(), appVorhanden: false, appLaeuft: false));

    [Fact, Trait("Annahme", "A6")]
    public void Startet_die_installierte_Version_wenn_der_Server_nicht_erreichbar_ist()
        => Assert.IsType<Schritt.Starten>(Updateentscheidung.Entscheide(new Serverantwort.NichtErreichbar("weg"), appVorhanden: true, appLaeuft: false));

    [Fact, Trait("Annahme", "A6")]
    public void Bricht_ab_wenn_der_Server_nicht_erreichbar_und_nichts_installiert_ist()
        => Assert.IsType<Schritt.Abbrechen>(Updateentscheidung.Entscheide(new Serverantwort.NichtErreichbar("weg"), appVorhanden: false, appLaeuft: false));

    [Fact, Trait("Annahme", "A28")]
    public void Bricht_ab_wenn_der_Server_die_Version_ablehnt()
        => Assert.IsType<Schritt.Abbrechen>(Updateentscheidung.Entscheide(new Serverantwort.VersionUngueltig("abc"), appVorhanden: true, appLaeuft: false));

    [Fact, Trait("Issue", "I1")]
    public void Beendet_mit_Hinweis_statt_zu_laden_wenn_die_App_laeuft()
    {
        var schritt = Updateentscheidung.Entscheide(new Serverantwort.Update(Neu), appVorhanden: true, appLaeuft: true);

        Assert.Contains("2.0.577.98", Assert.IsType<Schritt.Beenden>(schritt).Hinweis);
    }

    [Theory, Trait("Issue", "I2")]
    [InlineData(true)]
    [InlineData(false)]
    public void Startet_keine_zweite_Instanz_wenn_die_App_laeuft(bool serverErreichbar)
    {
        Serverantwort antwort = serverErreichbar ? new Serverantwort.Aktuell() : new Serverantwort.NichtErreichbar("weg");

        Assert.IsType<Schritt.Beenden>(Updateentscheidung.Entscheide(antwort, appVorhanden: true, appLaeuft: true));
    }

    [Fact, Trait("Vertrag", "VC3")]
    public void Startet_die_neue_Version_wenn_die_Pruefsumme_passt()
        => Assert.IsType<Schritt.Starten>(Updateentscheidung.NachDownload(pruefsummePasst: true, appVorhanden: false, "2.0.577.98"));

    [Fact, Trait("Annahme", "A29")]
    public void Startet_die_installierte_Version_wenn_die_Pruefsumme_falsch_ist()
        => Assert.IsType<Schritt.Starten>(Updateentscheidung.NachDownload(pruefsummePasst: false, appVorhanden: true, "2.0.577.98"));

    [Fact, Trait("Annahme", "A29")]
    public void Bricht_ab_wenn_die_Pruefsumme_falsch_und_nichts_installiert_ist()
        => Assert.IsType<Schritt.Abbrechen>(Updateentscheidung.NachDownload(pruefsummePasst: false, appVorhanden: false, "2.0.577.98"));
}
