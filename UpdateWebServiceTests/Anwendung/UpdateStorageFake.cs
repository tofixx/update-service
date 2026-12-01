using System.Security.Cryptography;
using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebServiceTests.Anwendung;

internal sealed class UpdateStorageFake : IUpdateStorage
{
    private readonly Dictionary<string, List<(Paketversion Paket, byte[] Inhalt)>> _apps = new();

    public UpdateStorageFake Mit(string app, string version, byte[] inhalt)
    {
        var paket = new Paketversion(Version.Parse(version), inhalt.Length, Convert.ToHexStringLower(SHA256.HashData(inhalt)));
        if (!_apps.TryGetValue(app, out var pakete)) _apps[app] = pakete = [];
        pakete.Add((paket, inhalt));
        return this;
    }

    public Task<IReadOnlyList<Paketversion>> VersionenAsync(string app, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<Paketversion>>(
            _apps.TryGetValue(app, out var pakete) ? pakete.Select(p => p.Paket).ToList() : []);

    public Task<Stream?> PaketAsync(string app, Version version, CancellationToken ct = default)
    {
        var inhalt = _apps.GetValueOrDefault(app)?.FirstOrDefault(p => p.Paket.Version == version).Inhalt;
        return Task.FromResult<Stream?>(inhalt is null ? null : new MemoryStream(inhalt));
    }

    public Task<bool> AktualisierenAsync(string app, CancellationToken ct = default)
        => Task.FromResult(_apps.ContainsKey(app));
}
