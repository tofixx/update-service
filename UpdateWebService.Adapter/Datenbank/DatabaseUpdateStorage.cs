using UpdateWebService.Kern.Anwendung;
using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebService.Adapter.Datenbank;

internal sealed class DatabaseUpdateStorage : IUpdateStorage
{
    public Task<IReadOnlyList<Paketversion>> VersionenAsync(string app, CancellationToken ct = default)
        => throw new NotImplementedException("DatabaseUpdateStorage ist nur ein Gerüst (README A9).");

    public Task<Stream?> PaketAsync(string app, Versionsnummer version, CancellationToken ct = default)
        => throw new NotImplementedException("DatabaseUpdateStorage ist nur ein Gerüst (README A9).");

    public Task<bool> AktualisierenAsync(string app, CancellationToken ct = default)
        => throw new NotImplementedException("DatabaseUpdateStorage ist nur ein Gerüst (README A9).");
}
