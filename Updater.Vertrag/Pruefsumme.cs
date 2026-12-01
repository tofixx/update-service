using System.Security.Cryptography;

namespace Updater.Vertrag;

public static class Pruefsumme
{
    public static async Task<string> BerechneAsync(Stream inhalt, CancellationToken ct = default)
        => Convert.ToHexStringLower(await SHA256.HashDataAsync(inhalt, ct));
}
