using UpdateWebService.Services;
using UpdateWebService.Storage;

namespace UpdateWebServiceTests.Services;

public class UpdateServiceTests
{
    private readonly UpdateService _service = new(new FakeStorage("1.0.172.5", "2.0.577.98", "1.2.352.32"), new[] { "App" });

    [Fact]
    public async Task Returns_the_newest_version_above_the_installed_one()
    {
        var newer = await _service.FindNewerVersionAsync("App", new Version(1, 0, 172, 5));

        Assert.Equal(new Version(2, 0, 577, 98), newer);
    }

    [Fact]
    public async Task Returns_nothing_when_the_installed_version_is_current()
    {
        var newer = await _service.FindNewerVersionAsync("App", new Version(2, 0, 577, 98));

        Assert.Null(newer);
    }

    [Fact]
    public async Task Treats_missing_version_parts_as_zero()
    {
        var service = new UpdateService(new FakeStorage("1.0.0.0"), new[] { "App" });

        var newer = await service.FindNewerVersionAsync("App", new Version(1, 0));

        Assert.Null(newer);
    }

    [Fact]
    public async Task Returns_the_stored_version_unchanged()
    {
        var service = new UpdateService(new FakeStorage("3.0"), new[] { "App" });

        var newer = await service.FindNewerVersionAsync("App", new Version(2, 0, 0, 0));

        Assert.Equal("3.0", newer?.ToString());
    }

    [Theory]
    [InlineData("Other")]
    [InlineData("..\\App")]
    [InlineData("app")]
    public async Task Serves_only_apps_on_the_whitelist(string app)
    {
        var storage = new FakeStorage("2.0");
        var service = new UpdateService(storage, new[] { "App" });

        Assert.Null(await service.FindNewerVersionAsync(app, new Version(1, 0)));
        Assert.Null(await service.GetFileStreamAsync(app, new Version(2, 0)));
        Assert.Empty(storage.AskedApps);
    }

    private class FakeStorage : IUpdateStorage
    {
        private readonly List<Version> _versions = new();

        public FakeStorage(params string[] versions)
        {
            foreach (var version in versions)
                _versions.Add(Version.Parse(version));
        }

        public List<string> AskedApps { get; } = new();

        public Task<IReadOnlyList<Version>> GetVersionsAsync(string app)
        {
            AskedApps.Add(app);
            return Task.FromResult<IReadOnlyList<Version>>(_versions);
        }

        public Task<Stream?> GetFileStreamAsync(string app, Version version)
        {
            AskedApps.Add(app);
            return Task.FromResult<Stream?>(new MemoryStream());
        }
    }
}
