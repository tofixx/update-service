using System.Diagnostics;
using Updater.Client;
using Updater.Vertrag;

namespace Bootloader;

internal static class Program
{
    private const string Versionsdateiname = "version.txt";

    public static async Task<int> Main()
    {
        var einstellungen = Einstellungen.Laden(AppContext.BaseDirectory);
        using var http = new HttpClient { BaseAddress = new Uri(einstellungen.Server), Timeout = TimeSpan.FromSeconds(5) };
        IUpdateService updateService = new UpdateServiceClient(http);

        var lokal = await PruefeInstallationAsync(einstellungen);                          // VC1
        var antwort = await FrageServerAsync(updateService, einstellungen, lokal);         // VC2
        var schritt = Updateentscheidung.Entscheide(antwort, lokal.Zustand);
        if (schritt is Schritt.LadenUndStarten laden)
            schritt = await LadeAsync(updateService, einstellungen, lokal, laden.Info);   // VC3

        return Abschliessen(schritt, einstellungen, lokal);                                // VC4
    }

    private sealed record LokalerStand(string AppDatei, string Versionsdatei, string Version, Installation Zustand);

    private static async Task<LokalerStand> PruefeInstallationAsync(Einstellungen einstellungen)
    {
        var appDatei = Path.Combine(einstellungen.Installationsordner, einstellungen.Datei);
        var versionsdatei = Path.Combine(einstellungen.Installationsordner, Versionsdateiname);

        Directory.CreateDirectory(einstellungen.Installationsordner);
        if (!File.Exists(versionsdatei))
            await File.WriteAllTextAsync(versionsdatei, Updateentscheidung.OhneInstallation);

        var appVorhanden = File.Exists(appDatei);
        var zustand = Updateentscheidung.Zustand(appVorhanden, appVorhanden && Dateisperre.IstGesperrt(appDatei));
        var version = Updateentscheidung.ZuPruefendeVersion(await File.ReadAllTextAsync(versionsdatei), zustand);
        Console.WriteLine($"{einstellungen.App}: installiert {(appVorhanden ? version : "nichts")}, frage {einstellungen.Server}");

        return new LokalerStand(appDatei, versionsdatei, version, zustand);
    }

    private static async Task<Serverantwort> FrageServerAsync(IUpdateService updateService, Einstellungen einstellungen, LokalerStand lokal)
    {
        try
        {
            var update = await updateService.PruefeAufUpdateAsync(einstellungen.App, lokal.Version);
            return update is null ? new Serverantwort.Aktuell() : new Serverantwort.Update(update);
        }
        catch (UngueltigeVersionFehler)
        {
            return new Serverantwort.VersionUngueltig(lokal.Version);
        }
        catch (Exception fehler) when (Netzwerkfehler.Ist(fehler))
        {
            return new Serverantwort.NichtErreichbar(fehler.Message);
        }
    }

    private static async Task<Schritt> LadeAsync(IUpdateService updateService, Einstellungen einstellungen, LokalerStand lokal, UpdateInfo update)
    {
        Console.WriteLine($"Lade {update.Version} ({update.Groesse} Bytes) ...");
        var download = lokal.AppDatei + ".download";
        try
        {
            try
            {
                await using var paket = await updateService.PaketAsync(einstellungen.App, update.Version);
                if (paket is null)
                    return NichtErreichbar($"Paket {update.Version} nicht gefunden.", lokal);

                await using var datei = File.Create(download);
                await paket.CopyToAsync(datei);
            }
            catch (Exception fehler) when (Netzwerkfehler.Ist(fehler))
            {
                return NichtErreichbar(fehler.Message, lokal);
            }

            string pruefsumme;
            await using (var datei = File.OpenRead(download))
                pruefsumme = await Pruefsumme.BerechneAsync(datei);

            var passt = pruefsumme == update.Sha256;
            if (passt)
            {
                try
                {
                    File.Move(download, lokal.AppDatei, overwrite: true);
                    await File.WriteAllTextAsync(lokal.Versionsdatei, update.Version);
                }
                catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
                {
                    return new Schritt.Abbrechen($"Konnte {einstellungen.Datei} nicht ersetzen (läuft die App noch?): {fehler.Message}");
                }
            }

            return Updateentscheidung.NachDownload(passt, lokal.Zustand, update.Version);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            return new Schritt.Abbrechen($"Download konnte nicht gespeichert werden: {fehler.Message}");
        }
        finally
        {
            File.Delete(download);
        }
    }

    private static int Abschliessen(Schritt schritt, Einstellungen einstellungen, LokalerStand lokal)
    {
        switch (schritt)
        {
            case Schritt.Starten starten:
                Console.WriteLine(starten.Hinweis);
                Process.Start(new ProcessStartInfo(lokal.AppDatei) { UseShellExecute = true, WorkingDirectory = einstellungen.Installationsordner });
                WarteAufTaste();
                return 0;
            case Schritt.Beenden beenden:
                Console.WriteLine(beenden.Hinweis);
                WarteAufTaste();
                return 0;
            case Schritt.Abbrechen abbrechen:
                Console.Error.WriteLine(abbrechen.Grund);
                WarteAufTaste(auchImRelease: true);
                return 1;
            default:
                throw new UnreachableException();
        }
    }

    private static Schritt NichtErreichbar(string grund, LokalerStand lokal)
        => Updateentscheidung.Entscheide(new Serverantwort.NichtErreichbar(grund), lokal.Zustand);

    private static void WarteAufTaste(bool auchImRelease = false)
    {
#if !DEBUG
        if (!auchImRelease) return;
#endif
        if (Console.IsInputRedirected) return;
        Console.WriteLine("Taste drücken zum Beenden.");
        Console.ReadKey(intercept: true);
    }
}
