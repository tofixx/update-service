using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebService.Kern.Anwendung;

public interface IUpdateStorage
{
    Task<IReadOnlyList<Paketversion>> VersionenAsync(string app, CancellationToken ct = default);

    Task<Stream?> PaketAsync(string app, Versionsnummer version, CancellationToken ct = default);

    Task<bool> AktualisierenAsync(string app, CancellationToken ct = default);
}
