using UpdateWebService.Kern.Domaene;

namespace UpdateWebService.Kern.Domaene;

public static class Versionsauswahl
{
    public static Paketversion? NeuesteNach(IEnumerable<Paketversion> alle, Version installiert)
        => alle.Where(paket => paket.Version > installiert).MaxBy(paket => paket.Version);
}
