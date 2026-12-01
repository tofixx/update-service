using System.Reflection;
using NetArchTest.Rules;
using Updater.Client;
using Updater.Vertrag;
using UpdateWebService.Adapter;
using UpdateWebService.Controllers;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Architektur;

public class ArchitekturTests
{
    private static readonly Assembly Vertrag = typeof(IUpdateService).Assembly;
    private static readonly Assembly Client = typeof(UpdateServiceClient).Assembly;
    private static readonly Assembly Kern = typeof(Versionsnummer).Assembly;
    private static readonly Assembly Adapter = typeof(StorageRegistrierung).Assembly;
    private static readonly Assembly WebService = typeof(UpdatesController).Assembly;

    [Fact]
    public void Kern_kennt_weder_Adapter_noch_WebService_noch_Frameworks()
        => AssertErfuellt(Types.InAssembly(Kern).ShouldNot().HaveDependencyOnAny(
            "UpdateWebService.Adapter",
            "UpdateWebService.Controllers",
            "UpdateWebService.Fehler",
            "Updater.Client",
            "Microsoft.AspNetCore",
            "Microsoft.Extensions",
            "System.Net.Http").GetResult());

    [Fact]
    public void Domaene_kennt_weder_Anwendung_noch_Vertrag()
        => AssertErfuellt(Types.InAssembly(Kern)
            .That().ResideInNamespace("UpdateWebService.Kern.Domaene")
            .ShouldNot().HaveDependencyOnAny("UpdateWebService.Kern.Anwendung", "Updater.Vertrag")
            .GetResult());

    [Fact]
    public void Werte_kennen_die_Regeln_nicht()
        => AssertErfuellt(Types.InAssembly(Kern)
            .That().ResideInNamespace("UpdateWebService.Kern.Domaene.Werte")
            .ShouldNot().HaveDependencyOn("UpdateWebService.Kern.Domaene.Regeln")
            .GetResult());

    [Fact]
    public void Adapter_kennt_den_WebService_nicht()
        => AssertErfuellt(Types.InAssembly(Adapter)
            .ShouldNot().HaveDependencyOnAny("UpdateWebService.Controllers", "UpdateWebService.Fehler", "Microsoft.AspNetCore")
            .GetResult());

    [Fact]
    public void Speicher_Implementierungen_sind_nicht_oeffentlich()
        => AssertErfuellt(Types.InAssembly(Adapter)
            .That().ImplementInterface(typeof(IUpdateStorage))
            .Should().NotBePublic()
            .GetResult());

    [Fact]
    public void Controller_sprechen_nur_mit_dem_Vertrag()
        => AssertErfuellt(Types.InAssembly(WebService)
            .That().ResideInNamespace("UpdateWebService.Controllers")
            .ShouldNot().HaveDependencyOnAny("UpdateWebService.Kern", "UpdateWebService.Adapter")
            .GetResult());

    [Fact]
    public void Vertrag_kennt_weder_Server_noch_Client_noch_Frameworks()
        => AssertErfuellt(Types.InAssembly(Vertrag).ShouldNot().HaveDependencyOnAny(
            "UpdateWebService",
            "Updater.Client",
            "Microsoft.AspNetCore",
            "Microsoft.Extensions",
            "System.Net.Http").GetResult());

    [Fact]
    public void Client_kennt_keinen_Server_Code()
        => AssertErfuellt(Types.InAssembly(Client)
            .ShouldNot().HaveDependencyOnAny("UpdateWebService", "Microsoft.AspNetCore")
            .GetResult());

    private static void AssertErfuellt(TestResult ergebnis)
        => Assert.True(ergebnis.IsSuccessful, "Regel verletzt von: " + string.Join(", ", ergebnis.FailingTypeNames ?? []));
}
