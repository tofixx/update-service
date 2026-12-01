using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using UpdateWebServiceTests.Adapter.Dateisystem;

namespace UpdateWebServiceTests.Integration;

public sealed class UpdateWebServiceFactory : WebApplicationFactory<Program>
{
    public const string App = "SampleApplication";

    private readonly Testverzeichnis _verzeichnis = new();

    public UpdateWebServiceFactory()
    {
        _verzeichnis.Erstelle("1.0.172.5", $"{App}.exe", [1]);
        _verzeichnis.Erstelle("2.0.577.96", $"{App}.exe", [1, 2]);
        _verzeichnis.Erstelle("2.0.577.98", $"{App}.exe", [1, 2, 3]);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("UpdateStorage:Provider", "Filesystem");
        builder.UseSetting("UpdateStorage:Dateisystem:BeimStartEinlesen", "true");
        builder.UseSetting("UpdateStorage:Dateisystem:Apps:0:Name", App);
        builder.UseSetting("UpdateStorage:Dateisystem:Apps:0:Basispfad", _verzeichnis.Pfad);
        builder.UseSetting("UpdateStorage:Dateisystem:Apps:0:Datei", $"{App}.exe");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing) _verzeichnis.Dispose();
    }
}
