using System.Diagnostics;
using Bootloader;

namespace BootloaderTests;

public sealed class DateisperreTests : IDisposable
{
    private readonly string _datei = Path.Combine(Directory.CreateTempSubdirectory("dateisperre-tests-").FullName, "App.exe");

    public DateisperreTests() => File.WriteAllBytes(_datei, [1, 2, 3]);

    public void Dispose()
    {
        File.SetAttributes(_datei, FileAttributes.Normal);
        Directory.Delete(Path.GetDirectoryName(_datei)!, recursive: true);
    }

    [Fact, Trait("Issue", "I5")]
    public void Meldet_eine_Datei_die_ein_anderer_offen_haelt_als_gesperrt()
    {
        using var offen = new FileStream(_datei, FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.True(Dateisperre.IstGesperrt(_datei));
    }

    [Fact, Trait("Issue", "I5")]
    public void Meldet_eine_laufende_Exe_als_gesperrt()
    {
        File.Copy(Path.Combine(Environment.SystemDirectory, "ping.exe"), _datei, overwrite: true);
        using var app = Process.Start(new ProcessStartInfo(_datei, "-n 30 127.0.0.1") { CreateNoWindow = true, UseShellExecute = false })!;
        try
        {
            Assert.True(Dateisperre.IstGesperrt(_datei));
        }
        finally
        {
            app.Kill();
            app.WaitForExit();
        }
    }

    [Fact, Trait("Issue", "I5")]
    public void Meldet_eine_freie_Datei_als_nicht_gesperrt()
        => Assert.False(Dateisperre.IstGesperrt(_datei));

    [Fact, Trait("Issue", "I5")]
    public void Meldet_eine_fehlende_Datei_als_nicht_gesperrt()
        => Assert.False(Dateisperre.IstGesperrt(_datei + ".fehlt"));

    [Fact, Trait("Annahme", "A30")]
    public void Wertet_fehlende_Schreibrechte_nicht_als_gesperrt()
    {
        File.SetAttributes(_datei, FileAttributes.ReadOnly);

        Assert.False(Dateisperre.IstGesperrt(_datei));
    }
}
