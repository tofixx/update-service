using Updater.Vertrag;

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

    public static Installation Zustand(bool appVorhanden, bool appGesperrt)
    {
        if (!appVorhanden)
            return Installation.Fehlt;

        if (appGesperrt)
            return Installation.Laeuft;

        return Installation.Vorhanden;
    }

    public static string ZuPruefendeVersion(Version? dateiversion, Installation installation)
    {
        if (installation == Installation.Fehlt || dateiversion == null)
            return OhneInstallation;

        return dateiversion.ToString();
    }

    public static Schritt Entscheide(Serverantwort antwort, Installation installation)
    {
        if (antwort is Serverantwort.VersionUngueltig ungueltig)
            return new Schritt.Abbrechen(Texte.VersionAbgelehnt(ungueltig.Version));

        if (installation == Installation.Laeuft)
        {
            if (antwort is Serverantwort.Update update)
                return new Schritt.Beenden(Texte.UpdateNachSchliessen(update.Info.Version));

            return new Schritt.Beenden(Texte.LaeuftBereits);
        }

        if (antwort is Serverantwort.Update neueVersion)
            return new Schritt.LadenUndStarten(neueVersion.Info);

        if (installation == Installation.Vorhanden)
        {
            if (antwort is Serverantwort.NichtErreichbar)
                return new Schritt.Starten(Texte.StarteOhneServer);

            return new Schritt.Starten(Texte.IstAktuell);
        }

        if (antwort is Serverantwort.NichtErreichbar nichtErreichbar)
            return new Schritt.Abbrechen(Texte.KeinServerUndNichtsInstalliert(nichtErreichbar.Grund));

        return new Schritt.Abbrechen(Texte.NichtsVerfuegbar);
    }

    public static Schritt NachDownload(bool pruefsummePasst, Installation installation, string version)
    {
        if (pruefsummePasst)
            return new Schritt.Starten(Texte.Aktualisiert(version));

        if (installation == Installation.Fehlt)
            return new Schritt.Abbrechen(Texte.PruefsummeFalschNichtsInstalliert);

        return new Schritt.Starten(Texte.PruefsummeFalschStarteInstallierte);
    }

    private static class Texte
    {
        public const string LaeuftBereits = "Die App läuft bereits.";
        public const string IstAktuell = "Installierte Version ist aktuell.";
        public const string NichtsVerfuegbar = "Nichts installiert und der Server hat keine Version.";
        public const string StarteOhneServer = "Server nicht erreichbar, starte die installierte Version.";
        public const string PruefsummeFalschNichtsInstalliert = "Prüfsumme falsch und nichts installiert.";
        public const string PruefsummeFalschStarteInstallierte = "Prüfsumme falsch, Download verworfen, starte die installierte Version.";

        public static string VersionAbgelehnt(string version)
        {
            return $"Der Server lehnt die Dateiversion '{version}' der App ab.";
        }

        public static string UpdateNachSchliessen(string version)
        {
            return $"Update auf {version} verfügbar, die App läuft noch: bitte schließen und den Bootloader erneut starten.";
        }

        public static string KeinServerUndNichtsInstalliert(string grund)
        {
            return $"Server nicht erreichbar und nichts installiert: {grund}";
        }

        public static string Aktualisiert(string version)
        {
            return $"Aktualisiert auf {version}.";
        }
    }
}
