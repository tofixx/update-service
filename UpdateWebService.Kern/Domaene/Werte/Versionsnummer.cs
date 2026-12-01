using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace UpdateWebService.Kern.Domaene.Werte;

public sealed record Versionsnummer : IComparable<Versionsnummer>
{
    private readonly int[] _teile;

    private Versionsnummer(int[] teile) => _teile = teile;

    public static bool TryParse(string? text, [NotNullWhen(true)] out Versionsnummer? versionsnummer)
    {
        versionsnummer = null;
        var teile = text?.Split('.');
        if (teile is null || teile.Length is < 2 or > 4) return false;

        var zahlen = new int[teile.Length];
        for (var i = 0; i < teile.Length; i++)
            if (teile[i].Length > 1 && teile[i][0] == '0'
                || !int.TryParse(teile[i], NumberStyles.None, CultureInfo.InvariantCulture, out zahlen[i])) return false;

        versionsnummer = new Versionsnummer(zahlen);
        return true;
    }

    public static Versionsnummer Parse(string text)
        => TryParse(text, out var versionsnummer) ? versionsnummer : throw new FormatException($"Keine gültige Versionsnummer: '{text}'.");

    public int CompareTo(Versionsnummer? andere)
    {
        if (andere is null) return 1;
        for (var i = 0; i < Math.Max(_teile.Length, andere._teile.Length); i++)
        {
            var vergleich = _teile.ElementAtOrDefault(i).CompareTo(andere._teile.ElementAtOrDefault(i));
            if (vergleich != 0) return vergleich;
        }
        return 0;
    }

    public bool Equals(Versionsnummer? andere) => CompareTo(andere) == 0;

    public override int GetHashCode() => string.Join('.', _teile.Reverse().SkipWhile(t => t == 0)).GetHashCode();

    public static bool operator <(Versionsnummer links, Versionsnummer rechts) => links.CompareTo(rechts) < 0;
    public static bool operator >(Versionsnummer links, Versionsnummer rechts) => links.CompareTo(rechts) > 0;

    public static implicit operator string(Versionsnummer versionsnummer) => versionsnummer.ToString();

    public override string ToString() => string.Join('.', _teile);
}
