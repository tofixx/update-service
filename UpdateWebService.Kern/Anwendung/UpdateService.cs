using Updater.Vertrag;
using UpdateWebService.Kern.Domaene.Regeln;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebService.Kern.Anwendung;

public sealed class UpdateService(IUpdateStorage storage) : IUpdateService, IUpdateVerwaltung
{
    public async Task<UpdateInfo?> PruefeAufUpdateAsync(string app, string installierteVersion, CancellationToken ct = default)
    {
        var installiert = Lies(installierteVersion, nameof(installierteVersion));
        var neueste = Versionsauswahl.NeuesteNach(await storage.VersionenAsync(app, ct), installiert);
        return neueste is null ? null : AlsUpdateInfo(neueste);
    }

    public async Task<IReadOnlyList<UpdateInfo>> VersionenAsync(string app, CancellationToken ct = default)
        => (await storage.VersionenAsync(app, ct)).OrderBy(paket => paket.Version).Select(AlsUpdateInfo).ToList();

    public Task<Stream?> PaketAsync(string app, string version, CancellationToken ct = default)
        => storage.PaketAsync(app, Lies(version, nameof(version)), ct);

    public async Task<IReadOnlyList<UpdateInfo>?> AktualisierenAsync(string app, CancellationToken ct = default)
    {
        if (!await storage.AktualisierenAsync(app, ct))
            return null;

        return await VersionenAsync(app, ct);
    }

    private static Version Lies(string text, string parameter)
        => Version.TryParse(text, out var version) && text == version.ToString()
            ? version
            : throw new ArgumentException($"Keine gültige Versionsnummer: '{text}' (2 bis 4 Zahlen ohne führende Nullen, z. B. 2.0.577.98).", parameter);

    private static UpdateInfo AlsUpdateInfo(Paketversion paket)
        => new(paket.Version.ToString(), paket.Groesse, paket.Sha256);
}
