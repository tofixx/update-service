namespace Updater.Vertrag;

public interface IUpdateService
{
    Task<UpdateInfo?> PruefeAufUpdateAsync(string app, string installierteVersion, CancellationToken ct = default);

    Task<IReadOnlyList<UpdateInfo>> VersionenAsync(string app, CancellationToken ct = default);

    Task<Stream?> PaketAsync(string app, string version, CancellationToken ct = default);
}
