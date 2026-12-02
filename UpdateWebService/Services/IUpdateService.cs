namespace UpdateWebService.Services;

public interface IUpdateService
{
    Task<Version?> FindNewerVersionAsync(string app, Version installed);

    Task<Stream?> GetFileStreamAsync(string app, Version version);
}
