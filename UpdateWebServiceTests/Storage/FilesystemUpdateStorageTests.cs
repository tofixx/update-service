using UpdateWebService.Storage;

namespace UpdateWebServiceTests.Storage;

public class FilesystemUpdateStorageTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("storage-tests-").FullName;
    private readonly FilesystemUpdateStorage _storage;

    public FilesystemUpdateStorageTests()
    {
        _storage = new FilesystemUpdateStorage(_root);
    }

    public void Dispose()
    {
        Directory.Delete(_root, recursive: true);
    }

    [Fact]
    public async Task Reads_version_folders_containing_the_app_file()
    {
        CreateAppFile("1.0.172.5");
        CreateAppFile("1.2.352.32");
        CreateAppFile("not-a-version");
        Directory.CreateDirectory(Path.Combine(_root, "App", "3.0"));

        var versions = await _storage.GetVersionsAsync("App");

        Assert.Equal(new[] { new Version(1, 0, 172, 5), new Version(1, 2, 352, 32) }, versions.Order());
    }

    [Fact]
    public async Task Returns_the_file_stream_of_a_version()
    {
        CreateAppFile("2.0.577.98", "new");

        using var fileStream = await _storage.GetFileStreamAsync("App", new Version(2, 0, 577, 98));

        Assert.NotNull(fileStream);
        Assert.Equal("new", await new StreamReader(fileStream).ReadToEndAsync());
    }

    [Fact]
    public async Task Returns_no_file_stream_for_an_unknown_version()
    {
        Assert.Null(await _storage.GetFileStreamAsync("App", new Version(9, 9)));
    }

    [Fact]
    public async Task Returns_no_versions_for_an_unknown_app()
    {
        Assert.Empty(await _storage.GetVersionsAsync("Unknown"));
    }

    private void CreateAppFile(string versionFolder, string content = "exe")
    {
        var folder = Path.Combine(_root, "App", versionFolder);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "App.exe"), content);
    }
}
