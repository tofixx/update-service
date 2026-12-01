using System.Security.Cryptography;
using System.Text.Json;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebService.Adapter.Dateisystem;

internal sealed class FilesystemUpdateStorage(DateisystemOptionen optionen) : IUpdateStorage
{
    private const string IndexDatei = "versionen.json";
    private static readonly JsonSerializerOptions JsonOptionen = new() { WriteIndented = true };

    public async Task EinlesenAsync(CancellationToken ct = default)
    {
        foreach (var app in optionen.Apps)
        {
            var eintraege = new List<IndexEintrag>();
            foreach (var ordner in Directory.EnumerateDirectories(app.Basispfad))
            {
                var datei = Path.Combine(ordner, app.Datei);
                if (!Versionsnummer.TryParse(Path.GetFileName(ordner), out var version) || !File.Exists(datei)) continue;
                eintraege.Add(new IndexEintrag(version.ToString(), new FileInfo(datei).Length, await HashAsync(datei, ct)));
            }

            await using var index = File.Create(Path.Combine(app.Basispfad, IndexDatei));
            await JsonSerializer.SerializeAsync(index, eintraege, JsonOptionen, ct);
        }
    }

    public async Task<IReadOnlyList<Paketversion>> VersionenAsync(string app, CancellationToken ct = default)
    {
        var eintrag = Finde(app);
        var pfad = eintrag is null ? null : Path.Combine(eintrag.Basispfad, IndexDatei);
        if (pfad is null || !File.Exists(pfad)) return [];

        await using var index = File.OpenRead(pfad);
        var eintraege = await JsonSerializer.DeserializeAsync<List<IndexEintrag>>(index, JsonOptionen, ct) ?? [];
        return eintraege.Select(e => new Paketversion(Versionsnummer.Parse(e.Version), e.Groesse, e.Sha256)).ToList();
    }

    public Task<Stream?> PaketAsync(string app, Versionsnummer version, CancellationToken ct = default)
    {
        var eintrag = Finde(app);
        var pfad = eintrag is null ? null : Path.Combine(eintrag.Basispfad, version.ToString(), eintrag.Datei);
        Stream? paket = pfad is not null && File.Exists(pfad)
            ? new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 81920, useAsync: true)
            : null;
        return Task.FromResult(paket);
    }

    private DateisystemApp? Finde(string app)
        => optionen.Apps.FirstOrDefault(a => string.Equals(a.Name, app, StringComparison.OrdinalIgnoreCase));

    private static async Task<string> HashAsync(string datei, CancellationToken ct)
    {
        await using var inhalt = File.OpenRead(datei);
        return Convert.ToHexStringLower(await SHA256.HashDataAsync(inhalt, ct));
    }

    private sealed record IndexEintrag(string Version, long Groesse, string Sha256);
}
