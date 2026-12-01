using UpdateWebService.Kern.Domaene.Werte;

namespace UpdateWebService.Kern.Domaene.Regeln;

public static class Versionsauswahl
{
    public static Paketversion? NeuesteNach(IEnumerable<Paketversion> alle, Versionsnummer installiert)
        => alle.Where(paket => paket.Version > installiert).MaxBy(paket => paket.Version);
}
