using System.Net;
using System.Security.Cryptography;
using System.Text.Json;

namespace UpdateWebServiceTests.Integration;

[Trait("Kategorie", "Integration")]
public sealed class UpdatesApiTests(UpdateWebServiceFactory factory) : IClassFixture<UpdateWebServiceFactory>
{
    private const string Basis = $"/api/apps/{UpdateWebServiceFactory.App}";
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<JsonElement> JsonAsync(HttpResponseMessage antwort)
        => JsonDocument.Parse(await antwort.Content.ReadAsStringAsync()).RootElement;

    [Fact, Trait("Vertrag", "VS1"), Trait("Annahme", "A24")]
    public async Task VS1_liefert_200_mit_UpdateInfo_als_JSON()
    {
        var antwort = await _client.GetAsync($"{Basis}/updates?currentVersion=1.0.172.5");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var json = await JsonAsync(antwort);
        Assert.Equal("2.0.577.98", json.GetProperty("version").GetString());
        Assert.Equal(3, json.GetProperty("groesse").GetInt64());
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData([1, 2, 3])), json.GetProperty("sha256").GetString());
    }

    [Fact, Trait("Vertrag", "VS1")]
    public async Task VS1_liefert_204_wenn_die_installierte_Version_aktuell_ist()
        => Assert.Equal(HttpStatusCode.NoContent, (await _client.GetAsync($"{Basis}/updates?currentVersion=2.0.577.98")).StatusCode);

    [Theory, Trait("Annahme", "A13")]
    [InlineData("updates?currentVersion=abc")]
    [InlineData("updates")]
    [InlineData("versions/abc/package")]
    public async Task Liefert_400_als_ProblemDetails_bei_ungueltiger_oder_fehlender_Version(string pfad)
    {
        var antwort = await _client.GetAsync($"{Basis}/{pfad}");

        Assert.Equal(HttpStatusCode.BadRequest, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
    }

    [Fact, Trait("Vertrag", "VS2")]
    public async Task VS2_liefert_alle_Versionen_aufsteigend()
    {
        var json = await JsonAsync(await _client.GetAsync($"{Basis}/versions"));

        Assert.Equal(["1.0.172.5", "2.0.577.96", "2.0.577.98"], json.EnumerateArray().Select(v => v.GetProperty("version").GetString()));
    }

    [Fact, Trait("Annahme", "A15")]
    public async Task VS2_liefert_leere_Liste_fuer_unbekannte_App()
    {
        var antwort = await _client.GetAsync("/api/apps/Unbekannt/versions");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Equal(0, (await JsonAsync(antwort)).GetArrayLength());
    }

    [Fact, Trait("Vertrag", "VS3")]
    public async Task VS3_liefert_das_Paket_als_Download()
    {
        var antwort = await _client.GetAsync($"{Basis}/versions/2.0.577.98/package");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Equal("application/octet-stream", antwort.Content.Headers.ContentType?.MediaType);
        Assert.Equal([1, 2, 3], await antwort.Content.ReadAsByteArrayAsync());
    }

    [Fact, Trait("Vertrag", "VS3")]
    public async Task VS3_liefert_404_fuer_unbekannte_Version()
        => Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync($"{Basis}/versions/9.9/package")).StatusCode);

    [Fact, Trait("Vertrag", "VS5")]
    public async Task VS5_liest_neu_ein_und_liefert_die_Versionen()
    {
        var antwort = await _client.PostAsync($"{Basis}/refresh", null);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Equal(["1.0.172.5", "2.0.577.96", "2.0.577.98"], (await JsonAsync(antwort)).EnumerateArray().Select(v => v.GetProperty("version").GetString()));
    }

    [Fact, Trait("Annahme", "A35")]
    public async Task VS5_liefert_404_fuer_unbekannte_App()
        => Assert.Equal(HttpStatusCode.NotFound, (await _client.PostAsync("/api/apps/Unbekannt/refresh", null)).StatusCode);

    [Fact, Trait("Vertrag", "VS5")]
    public async Task VS5_ist_kein_GET()
        => Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _client.GetAsync($"{Basis}/refresh")).StatusCode);
}
