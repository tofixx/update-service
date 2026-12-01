namespace Updater.Vertrag;

public static class UpdateRouten
{
    public const string Basis = "api/apps/{app}";
    public const string Updates = "updates";
    public const string Versionen = "versions";
    public const string Paket = "versions/{version}/package";
    public const string Aktualisieren = "refresh";
    public const string InstallierteVersion = "currentVersion";

    public static string UpdatesFuer(string app, string installierteVersion)
        => $"{BasisFuer(app)}/{Updates}?{InstallierteVersion}={Uri.EscapeDataString(installierteVersion)}";

    public static string VersionenFuer(string app)
        => $"{BasisFuer(app)}/{Versionen}";

    public static string PaketFuer(string app, string version)
        => $"{BasisFuer(app)}/{Paket.Replace("{version}", Uri.EscapeDataString(version))}";

    public static string AktualisierenFuer(string app)
        => $"{BasisFuer(app)}/{Aktualisieren}";

    private static string BasisFuer(string app)
        => Basis.Replace("{app}", Uri.EscapeDataString(app));
}
