using System.Diagnostics;
using Bootloader;
using Updater.Client;
using Updater.Vertrag;

var einstellungen = Einstellungen.Laden(AppContext.BaseDirectory);
var appDatei = Path.Combine(einstellungen.Installationsordner, einstellungen.Datei);
var versionsdatei = Path.Combine(einstellungen.Installationsordner, "version.txt");

Directory.CreateDirectory(einstellungen.Installationsordner);
if (!File.Exists(versionsdatei))
    await File.WriteAllTextAsync(versionsdatei, Updateentscheidung.OhneInstallation);

var appVorhanden = File.Exists(appDatei);
var version = Updateentscheidung.ZuPruefendeVersion(await File.ReadAllTextAsync(versionsdatei), appVorhanden);
Console.WriteLine($"{einstellungen.App}: installiert {(appVorhanden ? version : "nichts")}, frage {einstellungen.Server}");

using var http = new HttpClient { BaseAddress = new Uri(einstellungen.Server), Timeout = TimeSpan.FromSeconds(5) };
IUpdateService updateService = new UpdateServiceClient(http);

var appLaeuft = appVorhanden && LaeuftBereits(appDatei);
var schritt = Updateentscheidung.Entscheide(await FrageServerAsync(), appVorhanden, appLaeuft);
if (schritt is Schritt.LadenUndStarten laden)
    schritt = await LadeAsync(laden.Info);

switch (schritt)
{
    case Schritt.Starten starten:
        Console.WriteLine(starten.Hinweis);
        Process.Start(new ProcessStartInfo(appDatei) { UseShellExecute = true, WorkingDirectory = einstellungen.Installationsordner });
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

static bool LaeuftBereits(string pfad)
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

static void WarteAufTaste()
{
#if DEBUG
    if (Console.IsInputRedirected) return;
    Console.WriteLine("Taste drücken zum Beenden.");
    Console.ReadKey(intercept: true);
#endif
}

async Task<Serverantwort> FrageServerAsync()
{
    try
    {
        var update = await updateService.PruefeAufUpdateAsync(einstellungen.App, version);
        return update is null ? new Serverantwort.Aktuell() : new Serverantwort.Update(update);
    }
    catch (ArgumentException)
    {
        return new Serverantwort.VersionUngueltig(version);
    }
    catch (Exception fehler) when (fehler is HttpRequestException or TaskCanceledException)
    {
        return new Serverantwort.NichtErreichbar(fehler.Message);
    }
}

async Task<Schritt> LadeAsync(UpdateInfo update)
{
    Console.WriteLine($"Lade {update.Version} ({update.Groesse} Bytes) ...");
    var download = appDatei + ".download";
    try
    {
        await using (var paket = await updateService.PaketAsync(einstellungen.App, update.Version))
        {
            if (paket is null)
                return Updateentscheidung.Entscheide(new Serverantwort.NichtErreichbar($"Paket {update.Version} nicht gefunden."), appVorhanden, appLaeuft);

            await using var datei = File.Create(download);
            await paket.CopyToAsync(datei);
        }

        string pruefsumme;
        await using (var datei = File.OpenRead(download))
            pruefsumme = await Pruefsumme.BerechneAsync(datei);

        var passt = pruefsumme == update.Sha256;
        if (passt)
        {
            File.Move(download, appDatei, overwrite: true);
            await File.WriteAllTextAsync(versionsdatei, update.Version);
        }

        return Updateentscheidung.NachDownload(passt, appVorhanden, update.Version);
    }
    catch (Exception fehler) when (fehler is HttpRequestException or TaskCanceledException)
    {
        return Updateentscheidung.Entscheide(new Serverantwort.NichtErreichbar(fehler.Message), appVorhanden, appLaeuft);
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
