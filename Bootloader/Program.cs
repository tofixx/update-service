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

        var installation = await PruefeInstallationAsync(einstellungen);                          // VC1
        var antwort = await FrageServerAsync(updateService, einstellungen, installation);         // VC2
        var schritt = Updateentscheidung.Entscheide(antwort, installation.AppVorhanden, installation.AppLaeuft);
        if (schritt is Schritt.LadenUndStarten laden)
            schritt = await LadeAsync(updateService, einstellungen, installation, laden.Info);   // VC3

        return Abschliessen(schritt, einstellungen, installation);                                // VC4
    }

    private sealed record Installation(string AppDatei, string Versionsdatei, string Version, bool AppVorhanden, bool AppLaeuft);

    private static async Task<Installation> PruefeInstallationAsync(Einstellungen einstellungen)
    {
        var appDatei = Path.Combine(einstellungen.Installationsordner, einstellungen.Datei);
        var versionsdatei = Path.Combine(einstellungen.Installationsordner, Versionsdateiname);

        Directory.CreateDirectory(einstellungen.Installationsordner);
        if (!File.Exists(versionsdatei))
            await File.WriteAllTextAsync(versionsdatei, Updateentscheidung.OhneInstallation);

        var appVorhanden = File.Exists(appDatei);
        var version = Updateentscheidung.ZuPruefendeVersion(await File.ReadAllTextAsync(versionsdatei), appVorhanden);
        Console.WriteLine($"{einstellungen.App}: installiert {(appVorhanden ? version : "nichts")}, frage {einstellungen.Server}");

        return new Installation(appDatei, versionsdatei, version, appVorhanden, appVorhanden && LaeuftBereits(appDatei));
    }

    private static async Task<Serverantwort> FrageServerAsync(IUpdateService updateService, Einstellungen einstellungen, Installation installation)
    {
        try
        {
            var update = await updateService.PruefeAufUpdateAsync(einstellungen.App, installation.Version);
            return update is null ? new Serverantwort.Aktuell() : new Serverantwort.Update(update);
        }
        catch (ArgumentException)
        {
            return new Serverantwort.VersionUngueltig(installation.Version);
        }
        catch (Exception fehler) when (fehler is HttpRequestException or TaskCanceledException)
        {
            return new Serverantwort.NichtErreichbar(fehler.Message);
        }
    }

    private static async Task<Schritt> LadeAsync(IUpdateService updateService, Einstellungen einstellungen, Installation installation, UpdateInfo update)
    {
        Console.WriteLine($"Lade {update.Version} ({update.Groesse} Bytes) ...");
        var download = installation.AppDatei + ".download";
        try
        {
            await using (var paket = await updateService.PaketAsync(einstellungen.App, update.Version))
            {
                if (paket is null)
                    return NichtErreichbar($"Paket {update.Version} nicht gefunden.", installation);

                await using var datei = File.Create(download);
                await paket.CopyToAsync(datei);
            }

            string pruefsumme;
            await using (var datei = File.OpenRead(download))
                pruefsumme = await Pruefsumme.BerechneAsync(datei);

            var passt = pruefsumme == update.Sha256;
            if (passt)
            {
                File.Move(download, installation.AppDatei, overwrite: true);
                await File.WriteAllTextAsync(installation.Versionsdatei, update.Version);
            }

            return Updateentscheidung.NachDownload(passt, installation.AppVorhanden, update.Version);
        }
        catch (Exception fehler) when (fehler is HttpRequestException or TaskCanceledException)
        {
            return NichtErreichbar(fehler.Message, installation);
        }
        catch (Exception fehler) when (fehler is IOException or UnauthorizedAccessException)
        {
            return new Schritt.Abbrechen($"Konnte {einstellungen.Datei} nicht ersetzen (läuft die App noch?): {fehler.Message}");
        }
        finally
        {
            File.Delete(download);
        }
    }

    private static int Abschliessen(Schritt schritt, Einstellungen einstellungen, Installation installation)
    {
        switch (schritt)
        {
            case Schritt.Starten starten:
                Console.WriteLine(starten.Hinweis);
                Process.Start(new ProcessStartInfo(installation.AppDatei) { UseShellExecute = true, WorkingDirectory = einstellungen.Installationsordner });
                WarteAufTaste();
                return 0;
            case Schritt.Beenden beenden:
                Console.WriteLine(beenden.Hinweis);
                WarteAufTaste();
                return 0;
            case Schritt.Abbrechen abbrechen:
                Console.Error.WriteLine(abbrechen.Grund);
                WarteAufTaste();
                return 1;
            default:
                throw new UnreachableException();
        }
    }

    private static Schritt NichtErreichbar(string grund, Installation installation)
        => Updateentscheidung.Entscheide(new Serverantwort.NichtErreichbar(grund), installation.AppVorhanden, installation.AppLaeuft);

    private static bool LaeuftBereits(string pfad)
    {
        foreach (var prozess in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(pfad)))
        {
            using (prozess)
            {
                try
                {
                    if (string.Equals(prozess.MainModule?.FileName, pfad, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                catch (Exception fehler) when (fehler is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                }
            }
        }

        return false;
    }

    private static void WarteAufTaste()
    {
#if DEBUG
        if (Console.IsInputRedirected) return;
        Console.WriteLine("Taste drücken zum Beenden.");
        Console.ReadKey(intercept: true);
#endif
    }
}
