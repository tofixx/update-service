using System.Text.Json;
using Updater.Vertrag;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebService.Adapter.Dateisystem;

internal sealed class FilesystemUpdateStorage(DateisystemOptionen optionen) : IUpdateStorage
{
    private const string IndexDatei = "versionen.json";
    private static readonly JsonSerializerOptions JsonOptionen = new() { WriteIndented = true };

    private readonly SemaphoreSlim _indexSperre = new(1, 1);

    internal SemaphoreSlim AktualisierungsSperre { get; } = new(1, 1);

    public async Task EinlesenAsync(CancellationToken ct = default)
    {
        foreach (var app in optionen.Apps)
            await EinlesenAsync(app, ct);
    }

    public async Task<bool> AktualisierenAsync(string app, CancellationToken ct = default)
    {
        var eintrag = Finde(app);
        if (eintrag is null)
            return false;

        await EinlesenAsync(eintrag, ct);
        return true;
    }

    public async Task<IReadOnlyList<Paketversion>> VersionenAsync(string app, CancellationToken ct = default)
    {
        var eintrag = Finde(app);
        if (eintrag is null)
            return [];

        var pfad = Path.Combine(eintrag.Basispfad, IndexDatei);
        List<IndexEintrag> eintraege;
        await _indexSperre.WaitAsync(ct);
        try
        {
            if (!File.Exists(pfad))
                return [];

            await using var index = File.OpenRead(pfad);
            eintraege = await JsonSerializer.DeserializeAsync<List<IndexEintrag>>(index, JsonOptionen, ct) ?? [];
        }
        finally
        {
            _indexSperre.Release();
        }

        return eintraege.Select(e => new Paketversion(Version.Parse(e.Version), e.Groesse, e.Sha256)).ToList();
    }

    public Task<Stream?> PaketAsync(string app, Version version, CancellationToken ct = default)
    {
        var eintrag = Finde(app);
        var pfad = eintrag is null ? null : Path.Combine(eintrag.Basispfad, version.ToString(), eintrag.Datei);
        Stream? paket = pfad is not null && File.Exists(pfad)
            ? new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true)
            : null;
        return Task.FromResult(paket);
    }

    private async Task EinlesenAsync(DateisystemApp app, CancellationToken ct)
    {
        if (!await AktualisierungsSperre.WaitAsync(0, ct))
            throw new AktualisierungLaeuftFehler();

        try
        {
            var eintraege = await LiesVersionsordnerAsync(app, ct);
            var index = Path.Combine(app.Basispfad, IndexDatei);
            var neu = index + ".tmp";

            await using (var datei = File.Create(neu))
                await JsonSerializer.SerializeAsync(datei, eintraege, JsonOptionen, ct);

            await _indexSperre.WaitAsync(ct);
            try
            {
                File.Move(neu, index, overwrite: true);
            }
            finally
            {
                _indexSperre.Release();
            }
        }
        finally
        {
            AktualisierungsSperre.Release();
        }
    }

    private static async Task<List<IndexEintrag>> LiesVersionsordnerAsync(DateisystemApp app, CancellationToken ct)
    {
        var eintraege = new List<IndexEintrag>();
        foreach (var ordner in Directory.EnumerateDirectories(app.Basispfad))
        {
            var name = Path.GetFileName(ordner);
            var datei = Path.Combine(ordner, app.Datei);
            if (!Version.TryParse(name, out var version) || name != version.ToString() || !File.Exists(datei)) continue;
            eintraege.Add(new IndexEintrag(version.ToString(), new FileInfo(datei).Length, await HashAsync(datei, ct)));
        }

        return eintraege;
    }

    private DateisystemApp? Finde(string app)
        => optionen.Apps.FirstOrDefault(a => string.Equals(a.Name, app, StringComparison.OrdinalIgnoreCase));

    private static async Task<string> HashAsync(string datei, CancellationToken ct)
    {
        await using var inhalt = File.OpenRead(datei);
        return await Pruefsumme.BerechneAsync(inhalt, ct);
    }

    private sealed record IndexEintrag(string Version, long Groesse, string Sha256);
}
