namespace UpdateWebService.Adapter.Dateisystem;

public sealed class DateisystemOptionen
{
    public bool BeimStartEinlesen { get; init; }

    public IReadOnlyList<DateisystemApp> Apps { get; init; } = [];
}

public sealed record DateisystemApp(string Name, string Basispfad, string Datei);
