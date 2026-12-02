namespace UpdateWebService.Storage;

public class FilesystemUpdateStorage : IUpdateStorage
{
    private readonly string _root;

    public FilesystemUpdateStorage(string root)
    {
        _root = root;
    }

    public Task<IReadOnlyList<Version>> GetVersionsAsync(string app)
    {
        IReadOnlyList<Version> versions = FindAppFiles(app).Keys.ToList();
        return Task.FromResult(versions);
    }

    public Task<Stream?> GetFileStreamAsync(string app, Version version)
    {
        Stream? fileStream = null;
        if (FindAppFiles(app).TryGetValue(version, out var path))
            fileStream = File.OpenRead(path);

        return Task.FromResult(fileStream);
    }

    private Dictionary<Version, string> FindAppFiles(string app)
    {
        var appFiles = new Dictionary<Version, string>();
        var appFolder = Path.Combine(_root, app);
        if (!Directory.Exists(appFolder))
            return appFiles;

        foreach (var versionFolder in Directory.GetDirectories(appFolder))
        {
            var path = Path.Combine(versionFolder, app + ".exe");
            if (Version.TryParse(Path.GetFileName(versionFolder), out var version) && File.Exists(path))
                appFiles[version] = path;
        }

        return appFiles;
    }
}
