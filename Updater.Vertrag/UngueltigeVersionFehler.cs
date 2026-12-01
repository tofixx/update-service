namespace Updater.Vertrag;

public sealed class UngueltigeVersionFehler(string meldung) : Exception(meldung);
