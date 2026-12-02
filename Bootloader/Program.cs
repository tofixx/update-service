using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;

namespace Bootloader;

internal static class Program
{
    private const string Server = "http://localhost:5150";
    private const string App = "SampleApplication";

    public static async Task<int> Main()
    {
        // One bootloader at a time, otherwise downloads could interfere with each other.
        using var single = new Mutex(true, "Bootloader." + App, out var isFirst);
        if (!isFirst)
        {
            Console.WriteLine("Bootloader is already running.");
            return 0;
        }

        // A running app cannot be replaced, so neither update nor start a second instance.
        if (Process.GetProcessesByName(App).Length > 0)
        {
            Console.WriteLine($"{App} is already running.");
            return 0;
        }

        var appFolder = Path.Combine(AppContext.BaseDirectory, App);
        var appFile = Path.Combine(appFolder, App + ".exe");
        var installed = GetInstalledVersion(appFile);
        Console.WriteLine($"{App}: installed {installed}, asking {Server}");

        // HttpClient's default timeout for server debugging
        using var http = new HttpClient { BaseAddress = new Uri(Server) };
        try
        {
            var newer = await FindNewerVersionAsync(http, installed);
            if (newer != null)
                await DownloadAndReplaceAppAsync(http, newer, appFolder, appFile);
        }
        catch (Exception error)
        {
            // Any update failure must not prevent starting the installed app.
            Console.WriteLine($"Update failed: {error.Message}");
        }

        if (!File.Exists(appFile))
        {
            Console.WriteLine("No app installed.");
            return 1;
        }

        Process.Start(new ProcessStartInfo(appFile) { UseShellExecute = true, WorkingDirectory = appFolder });
        return 0;
    }

    private static Version GetInstalledVersion(string appFile)
    {
        if (!File.Exists(appFile))
            return new Version(0, 0);

        var info = FileVersionInfo.GetVersionInfo(appFile);
        var installed = new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart);
        return installed;
    }

    private static async Task<Version?> FindNewerVersionAsync(HttpClient http, Version installed)
    {
        var response = await http.GetAsync($"api/apps/{App}/updates?currentVersion={installed}");
        response.EnsureSuccessStatusCode();
        if (response.StatusCode == HttpStatusCode.NoContent)
            return null;

        var update = await response.Content.ReadFromJsonAsync<Update>();
        var newer = update?.Version;
        return newer;
    }

    private static async Task DownloadAndReplaceAppAsync(
        HttpClient http, Version version, string appFolder, string appFile)
    {
        Console.WriteLine($"Downloading {version} ...");
        Directory.CreateDirectory(appFolder);

        // Replace the current app version only when the download completes.
        var download = appFile + ".download";
        try
        {
            // No deadline on purpose: large or slow downloads must finish; a stalled one ends when the console is closed.
            using (var serverFile = await http.GetStreamAsync($"api/apps/{App}/versions/{version}/file"))
            using (var file = File.Create(download))
            {
                await serverFile.CopyToAsync(file);
            }

            File.Move(download, appFile, true);
        }
        finally
        {
            // File.Delete ignores a missing file, so no check after a successful move is needed.
            File.Delete(download);
        }

        Console.WriteLine($"Updated to {version}.");
    }

    // System.Text.Json reads Version itself: invalid throws JsonException, null or missing arrives as null despite the type and means no update.
    private sealed record Update(Version Version);
}
