namespace UpdateWebService.Storage;

public class DatabaseUpdateStorage : IUpdateStorage
{
    public Task<IReadOnlyList<Version>> GetVersionsAsync(string app)
    {
        throw new NotImplementedException("The task only asks to provide for a database.");
    }

    public Task<Stream?> GetFileStreamAsync(string app, Version version)
    {
        throw new NotImplementedException("The task only asks to provide for a database.");
    }
}
