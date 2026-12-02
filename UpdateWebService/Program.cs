using UpdateWebService.Services;
using UpdateWebService.Storage;

var builder = WebApplication.CreateBuilder(args);

var provider = builder.Configuration["UpdateStorage:Provider"];
if (provider == "Filesystem")
{
    var path = builder.Configuration["UpdateStorage:Path"];
    if (string.IsNullOrEmpty(path))
        path = AppContext.BaseDirectory; // Without a configured path, use base dir.
    if (!Directory.Exists(path))
        throw new InvalidOperationException($"UpdateStorage:Path '{path}' does not exist.");

    builder.Services.AddSingleton<IUpdateStorage>(new FilesystemUpdateStorage(path));
}
else if (provider == "Database")
    builder.Services.AddSingleton<IUpdateStorage, DatabaseUpdateStorage>();
else
    throw new InvalidOperationException($"Unknown UpdateStorage:Provider '{provider}'.");

var apps = builder.Configuration.GetSection("Apps").Get<string[]>();
if (apps == null || apps.Length == 0)
    throw new InvalidOperationException("No apps configured under 'Apps'.");

builder.Services.AddSingleton<IUpdateService>(services => new UpdateService(services.GetRequiredService<IUpdateStorage>(), apps));
builder.Services.AddControllers();

var webService = builder.Build();
webService.MapControllers();
webService.Run();
