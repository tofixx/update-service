using System.Net;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Updater.Client;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Integration;

[Trait("Kategorie", "Integration")]
public sealed class FehlerabbildungTests(UpdateWebServiceFactory factory) : IClassFixture<UpdateWebServiceFactory>
{
    private const string InterneMeldung = "intern: Index kaputt";

    private sealed class WerfenderStorage : IUpdateStorage
    {
        public Task<IReadOnlyList<Paketversion>> VersionenAsync(string app, CancellationToken ct = default) => throw new ArgumentException(InterneMeldung);
        public Task<Stream?> PaketAsync(string app, Version version, CancellationToken ct = default) => throw new ArgumentException(InterneMeldung);
        public Task<bool> AktualisierenAsync(string app, CancellationToken ct = default) => throw new ArgumentException(InterneMeldung);
    }

    private HttpClient ClientMitInternemFehler()
        => factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton<IUpdateStorage>(new WerfenderStorage()))).CreateClient();

    [Fact, Trait("Issue", "I6")]
    public async Task Interner_Fehler_wird_500_ohne_interne_Meldung()
    {
        var antwort = await ClientMitInternemFehler().GetAsync($"/api/apps/{UpdateWebServiceFactory.App}/updates?currentVersion=1.0");

        Assert.Equal(HttpStatusCode.InternalServerError, antwort.StatusCode);
        Assert.DoesNotContain(InterneMeldung, await antwort.Content.ReadAsStringAsync());
    }

    [Fact, Trait("Issue", "I6")]
    public async Task Client_meldet_internen_Fehler_nicht_als_ungueltige_Version()
        => await Assert.ThrowsAsync<HttpRequestException>(
            () => new UpdateServiceClient(ClientMitInternemFehler()).PruefeAufUpdateAsync(UpdateWebServiceFactory.App, "1.0"));
}
