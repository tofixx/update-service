using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Domaene.Werte;

public class VersionsnummerTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("1..2")]
    [InlineData("1.-2.3")]
    public void TryParse_lehnt_ungueltigen_Text_ab(string? text)
        => AssertUngueltig(text);

    [Fact]
    public void Parse_wirft_bei_ungueltigem_Text()
        => Assert.Throws<FormatException>(() => Versionsnummer.Parse("abc"));

    [Fact]
    public void Laesst_sich_als_string_verwenden()
    {
        string text = Versionsnummer.Parse("2.0.577.98");

        Assert.Equal("2.0.577.98", text);
    }

    [Theory, Trait("Annahme", "A1")]
    [InlineData("1.10", "1.9")]
    [InlineData("2.0.577.98", "2.0.577.96")]
    [InlineData("2.0.577.96", "1.2.352.32")]
    public void Vergleicht_numerisch_nicht_als_Text(string neuer, string aelter)
        => Assert.True(Versionsnummer.Parse(neuer) > Versionsnummer.Parse(aelter));

    [Fact, Trait("Annahme", "A1")]
    public void Gleiche_Nummern_sind_gleich()
        => Assert.Equal(Versionsnummer.Parse("1.0.172.5"), Versionsnummer.Parse("1.0.172.5"));

    [Theory, Trait("Annahme", "A2")]
    [InlineData("0.0")]
    [InlineData("1.0.0.0")]
    [InlineData("10.20.300.4000")]
    public void TryParse_laesst_null_ohne_fuehrende_Nullen_zu(string text)
        => AssertGueltig(text);

    [Theory, Trait("Annahme", "A2")]
    [InlineData("01.2")]
    [InlineData("1.00")]
    [InlineData("1.0.007.5")]
    public void TryParse_lehnt_fuehrende_Nullen_ab(string text)
        => AssertUngueltig(text);

    [Theory, Trait("Annahme", "A3")]
    [InlineData("1.2")]
    [InlineData("1.2.3")]
    [InlineData("2.0.577.98")]
    public void TryParse_liest_zwei_bis_vier_Teile(string text)
        => AssertGueltig(text);

    [Theory, Trait("Annahme", "A3")]
    [InlineData("1")]
    [InlineData("1.2.3.4.5")]
    public void TryParse_lehnt_weniger_als_zwei_oder_mehr_als_vier_Teile_ab(string text)
        => AssertUngueltig(text);

    [Fact, Trait("Annahme", "A4")]
    public void Fehlende_Teile_zaehlen_als_null()
    {
        var kurz = Versionsnummer.Parse("1.0");
        var lang = Versionsnummer.Parse("1.0.0");

        Assert.Equal(kurz, lang);
        Assert.Equal(kurz.GetHashCode(), lang.GetHashCode());
        Assert.True(kurz < Versionsnummer.Parse("1.0.1"));
    }

    [Fact, Trait("Annahme", "A5")]
    public void TryParse_liest_den_groessten_int_als_Teil()
        => AssertGueltig("2147483647.0");

    [Fact, Trait("Annahme", "A5")]
    public void TryParse_lehnt_Teile_ueber_int_ab()
        => AssertUngueltig("2147483648.0");

    private static void AssertGueltig(string text)
    {
        Assert.True(Versionsnummer.TryParse(text, out var versionsnummer));
        Assert.Equal(text, versionsnummer.ToString());
    }

    private static void AssertUngueltig(string? text)
    {
        Assert.False(Versionsnummer.TryParse(text, out var versionsnummer));
        Assert.Null(versionsnummer);
    }
}
