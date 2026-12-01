using System.Diagnostics;
using Updater.Vertrag;

namespace Bootloader;

public abstract record Serverantwort
{
    public sealed record Update(UpdateInfo Info) : Serverantwort;
    public sealed record Aktuell : Serverantwort;
    public sealed record VersionUngueltig(string Version) : Serverantwort;
    public sealed record NichtErreichbar(string Grund) : Serverantwort;
}

public abstract record Schritt
{
    public sealed record Starten(string Hinweis) : Schritt;
    public sealed record LadenUndStarten(UpdateInfo Info) : Schritt;
    public sealed record Abbrechen(string Grund) : Schritt;
    public sealed record Beenden(string Hinweis) : Schritt;
}

public static class Updateentscheidung
{
    public const string OhneInstallation = "0.0";

    public static string ZuPruefendeVersion(string? versionsdatei, bool appVorhanden)
        => appVorhanden && !string.IsNullOrWhiteSpace(versionsdatei) ? versionsdatei.Trim() : OhneInstallation;

    public static Schritt Entscheide(Serverantwort antwort, bool appVorhanden, bool appLaeuft) => antwort switch
    {
        Serverantwort.Update update when appLaeuft => new Schritt.Beenden(
            $"Update auf {update.Info.Version} verfügbar, die App läuft noch: bitte schließen und den Bootloader erneut starten."),
        Serverantwort.Aktuell or Serverantwort.NichtErreichbar when appLaeuft => new Schritt.Beenden("Die App läuft bereits."),
        Serverantwort.Update update => new Schritt.LadenUndStarten(update.Info),
        Serverantwort.Aktuell when appVorhanden => new Schritt.Starten("Installierte Version ist aktuell."),
        Serverantwort.Aktuell => new Schritt.Abbrechen("Nichts installiert und der Server hat keine Version."),
        Serverantwort.VersionUngueltig ungueltig => new Schritt.Abbrechen($"Der Server lehnt die Version '{ungueltig.Version}' aus version.txt ab."),
        Serverantwort.NichtErreichbar when appVorhanden => new Schritt.Starten("Server nicht erreichbar, starte die installierte Version."),
        Serverantwort.NichtErreichbar weg => new Schritt.Abbrechen($"Server nicht erreichbar und nichts installiert: {weg.Grund}"),
        _ => throw new UnreachableException()
    };

    public static Schritt NachDownload(bool pruefsummePasst, bool appVorhanden, string version) => (pruefsummePasst, appVorhanden) switch
    {
        (true, _) => new Schritt.Starten($"Aktualisiert auf {version}."),
        (false, true) => new Schritt.Starten("Prüfsumme falsch, Download verworfen, starte die installierte Version."),
        (false, false) => new Schritt.Abbrechen("Prüfsumme falsch und nichts installiert.")
    };
}
