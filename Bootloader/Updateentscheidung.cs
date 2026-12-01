using System.Diagnostics;
using Updater.Vertrag;
using static Bootloader.Schritt;

namespace Bootloader;

public enum Installation { Fehlt, Vorhanden, Laeuft }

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

    public static Installation Zustand(bool appVorhanden, bool appGesperrt) => (appVorhanden, appGesperrt) switch
    {
        (false, _) => Installation.Fehlt,
        (true, false) => Installation.Vorhanden,
        (true, true) => Installation.Laeuft
    };

    public static string ZuPruefendeVersion(string? versionsdatei, Installation installation)
        => installation != Installation.Fehlt && !string.IsNullOrWhiteSpace(versionsdatei) ? versionsdatei.Trim() : OhneInstallation;

    public static Schritt Entscheide(Serverantwort antwort, Installation installation) => (antwort, installation) switch
    {
        // Serverantwort                     Installation             → Schritt
        (Serverantwort.VersionUngueltig u,   _)                       => new Abbrechen(Texte.VersionAbgelehnt(u.Version)),

        (Serverantwort.Update u,             Installation.Laeuft)     => new Beenden(Texte.UpdateNachSchliessen(u.Info.Version)),
        (Serverantwort.Update u,             _)                       => new LadenUndStarten(u.Info),

        (Serverantwort.Aktuell,              Installation.Laeuft)     => new Beenden(Texte.LaeuftBereits),
        (Serverantwort.Aktuell,              Installation.Vorhanden)  => new Starten(Texte.IstAktuell),
        (Serverantwort.Aktuell,              Installation.Fehlt)      => new Abbrechen(Texte.NichtsVerfuegbar),

        (Serverantwort.NichtErreichbar,      Installation.Laeuft)     => new Beenden(Texte.LaeuftBereits),
        (Serverantwort.NichtErreichbar,      Installation.Vorhanden)  => new Starten(Texte.StarteOhneServer),
        (Serverantwort.NichtErreichbar n,    Installation.Fehlt)      => new Abbrechen(Texte.KeinServerUndNichtsInstalliert(n.Grund)),

        _ => throw new UnreachableException()
    };

    public static Schritt NachDownload(bool pruefsummePasst, Installation installation, string version) => (pruefsummePasst, installation) switch
    {
        // Prüfsumme   Installation          → Schritt
        (true,         _)                    => new Starten(Texte.Aktualisiert(version)),
        (false,        Installation.Fehlt)   => new Abbrechen(Texte.PruefsummeFalschNichtsInstalliert),
        (false,        _)                    => new Starten(Texte.PruefsummeFalschStarteInstallierte)
    };

    private static class Texte
    {
        public const string LaeuftBereits = "Die App läuft bereits.";
        public const string IstAktuell = "Installierte Version ist aktuell.";
        public const string NichtsVerfuegbar = "Nichts installiert und der Server hat keine Version.";
        public const string StarteOhneServer = "Server nicht erreichbar, starte die installierte Version.";
        public const string PruefsummeFalschNichtsInstalliert = "Prüfsumme falsch und nichts installiert.";
        public const string PruefsummeFalschStarteInstallierte = "Prüfsumme falsch, Download verworfen, starte die installierte Version.";

        public static string VersionAbgelehnt(string version) => $"Der Server lehnt die Version '{version}' aus version.txt ab.";
        public static string UpdateNachSchliessen(string version) => $"Update auf {version} verfügbar, die App läuft noch: bitte schließen und den Bootloader erneut starten.";
        public static string KeinServerUndNichtsInstalliert(string grund) => $"Server nicht erreichbar und nichts installiert: {grund}";
        public static string Aktualisiert(string version) => $"Aktualisiert auf {version}.";
    }
}
