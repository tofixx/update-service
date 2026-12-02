namespace UpdateWebService.Storage;

public interface IUpdateStorage
{
    Task<IReadOnlyList<Version>> GetVersionsAsync(string app);

    Task<Stream?> GetFileStreamAsync(string app, Version version);
}
