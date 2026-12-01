namespace UpdateWebServiceTests.Adapter.Dateisystem;

internal sealed class Testverzeichnis : IDisposable
{
    public string Pfad { get; } = Directory.CreateTempSubdirectory("updater-tests-").FullName;

    public void Erstelle(string ordner, string datei, byte[] inhalt)
    {
        var verzeichnis = Directory.CreateDirectory(Path.Combine(Pfad, ordner));
        File.WriteAllBytes(Path.Combine(verzeichnis.FullName, datei), inhalt);
    }

    public void Dispose()
    {
        if (Directory.Exists(Pfad)) Directory.Delete(Pfad, recursive: true);
    }
}
