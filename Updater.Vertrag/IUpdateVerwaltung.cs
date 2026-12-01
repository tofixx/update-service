namespace Updater.Vertrag;

public interface IUpdateVerwaltung
{
    Task<IReadOnlyList<UpdateInfo>?> AktualisierenAsync(string app, CancellationToken ct = default);
}
