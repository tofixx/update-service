using UpdateWebService.Storage;

namespace UpdateWebService.Services;

public class UpdateService : IUpdateService
{
    private readonly IUpdateStorage _storage;
    private readonly List<string> _apps;

    public UpdateService(IUpdateStorage storage, IEnumerable<string> apps)
    {
        _storage = storage;
        _apps = apps.ToList();
    }

    public async Task<Version?> FindNewerVersionAsync(string app, Version installed)
    {
        if (!IsWhitelisted(app))
            return null;

        var versions = await _storage.GetVersionsAsync(app);
        var installedPadded = WithMissingPartsAsZero(installed);
        var newerVersions = versions.Where(version => WithMissingPartsAsZero(version) > installedPadded);

        // MaxBy returns null when no version is newer.
        var newest = newerVersions.MaxBy(WithMissingPartsAsZero);
        return newest;
    }

    public async Task<Stream?> GetFileStreamAsync(string app, Version version)
    {
        if (!IsWhitelisted(app))
            return null;

        var fileStream = await _storage.GetFileStreamAsync(app, version);
        return fileStream;
    }

    // Serve only configured apps: the name from the URL becomes a storage path.
    private bool IsWhitelisted(string app)
    {
        var isWhitelisted = _apps.Contains(app, StringComparer.Ordinal);
        return isWhitelisted;
    }

    // Compare missing version parts as 0: System.Version stores them as -1, so 1.0 < 1.0.0.
    private static Version WithMissingPartsAsZero(Version version)
    {
        var padded = new Version(version.Major, version.Minor, Math.Max(version.Build, 0), Math.Max(version.Revision, 0));
        return padded;
    }
}
