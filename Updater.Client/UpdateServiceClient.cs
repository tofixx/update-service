using System.Net;
using System.Net.Http.Json;
using Updater.Vertrag;

namespace Updater.Client;

public sealed class UpdateServiceClient(HttpClient http) : IUpdateService
{
    public async Task<UpdateInfo?> PruefeAufUpdateAsync(string app, string installierteVersion, CancellationToken ct = default)
    {
        using var antwort = await http.GetAsync(UpdateRouten.UpdatesFuer(app, installierteVersion), ct);
        if (antwort.StatusCode == HttpStatusCode.NoContent)
            return null;

        await PruefeAsync(antwort, ct);
        return await antwort.Content.ReadFromJsonAsync<UpdateInfo>(ct);
    }

    public async Task<IReadOnlyList<UpdateInfo>> VersionenAsync(string app, CancellationToken ct = default)
    {
        using var antwort = await http.GetAsync(UpdateRouten.VersionenFuer(app), ct);
        await PruefeAsync(antwort, ct);
        return await antwort.Content.ReadFromJsonAsync<List<UpdateInfo>>(ct) ?? [];
    }

    public async Task<Stream?> PaketAsync(string app, string version, CancellationToken ct = default)
    {
        var antwort = await http.GetAsync(UpdateRouten.PaketFuer(app, version), HttpCompletionOption.ResponseHeadersRead, ct);
        try
        {
            if (antwort.StatusCode == HttpStatusCode.NotFound)
            {
                antwort.Dispose();
                return null;
            }

            await PruefeAsync(antwort, ct);
            return await antwort.Content.ReadAsStreamAsync(ct);
        }
        catch
        {
            antwort.Dispose();
            throw;
        }
    }

    private static async Task PruefeAsync(HttpResponseMessage antwort, CancellationToken ct)
    {
        if (antwort.StatusCode == HttpStatusCode.BadRequest)
        {
            var problem = await antwort.Content.ReadFromJsonAsync<Problem>(ct);
            throw new UngueltigeVersionFehler(problem?.Detail ?? problem?.Title ?? "Ungültige Anfrage.");
        }

        antwort.EnsureSuccessStatusCode();
    }

    private sealed record Problem(string? Title, string? Detail);
}
