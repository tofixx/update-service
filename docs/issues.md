# Offene Punkte und bekannte Issues

[← README](../README.md)

## Offen

- **Security-Review fehlt grundsätzlich.** Bekannte Ansatzpunkte: VS5 ohne Authentifizierung (A34); Bootloader spricht HTTP, Prüfsumme kommt über denselben Kanal wie das Paket (keine Signatur, schützt nur vor kaputten Downloads, nicht vor Manipulation); Bootloader startet die geladene Datei ohne weitere Prüfung.
- **Kein Rate-Limiting (DoS).** Jeder Refresh (VS5) liest alle Versionsordner und hasht alle Dateien. Parallel wird zwar abgewiesen (409), nacheinander lässt er sich aber beliebig oft auslösen und belegt dann Platte und CPU. Ebenso sind VS1–VS3 unbegrenzt. Abhilfe: Authentifizierung für VS5, ASP.NET-Rate-Limiter je Client.
- **Caching der Versionen.** Der Index wird bei jeder VS1/VS2-Anfrage aus `versionen.json` gelesen (kein Cache). Bei Last: Index je App im Speicher halten, beim Einlesen und Refresh austauschen; der Kern bleibt davon unberührt. Bei mehreren Service-Instanzen bräuchte es eine gemeinsame Quelle (Datenbank-Adapter).

## Bekannte Issues

| ID | zu | Befund | Status |
|---|---|---|---|
| I1 | VC3, A30 | App läuft und ein Update steht an: Bootloader stürzt mit `UnauthorizedAccessException` ab (Windows sperrt die laufende EXE, gefangen wird nur `IOException`). Kein Schaden: Download wird verworfen, alte EXE und `version.txt` bleiben, nach Schließen der App klappt das Update. A30 („Abbruch mit Hinweis“) ist damit nicht erfüllt | ✅ behoben (Test 07): Bootloader erkennt die laufende App und zeigt einen Hinweis; gesperrte Datei wird zusätzlich abgefangen |
| I2 | VC4 | App läuft und ist aktuell: Bootloader startet sie ein zweites Mal, ohne zu prüfen, ob sie schon läuft | ✅ behoben (Test 08): kein zweiter Start, Hinweis „läuft bereits“ |
| I3 | VC5, A16 | Bootloader wurde mehrfach unter derselben Version `1.0.0` neu veröffentlicht. Der Index kennt dann den alten Hash, bis Refresh oder Neustart; ein Client mit Prüfung würde den Download ablehnen | offen: je Veröffentlichung Version erhöhen (`<Version>` im csproj und Ordnername) |
| I4 | VS5, A16 | Refresh schreibt `versionen.json` mit `File.Create`, während parallele Anfragen sie lesen können; dann scheitert eine der beiden mit einem Dateizugriffsfehler (500) | ✅ behoben (`FilesystemUpdateStorageSperreTests`, Integration 409): Ordner lesen und hashen vorab ohne Sperre, Index in `.tmp` schreiben und austauschen; eine Aktualisierung zur Zeit (zweite → 409), Lesende warten kurz auf den Tausch. Gilt nur innerhalb eines Service-Prozesses |
| I5 | VC4, A30 | Laufende App wird über `Process.MainModule` erkannt; bei Prozessen eines anderen Benutzers oder mit Adminrechten schlägt der Zugriff fehl und die App gilt als nicht laufend. Dann greift beim Update nur das Sicherheitsnetz (Abbruch mit Hinweis), bei aktueller App startet eine zweite Instanz | ✅ behoben (Tests 07/08, `DateisperreTests`): Erkennung über die Dateisperre statt über die Prozessliste, funktioniert für jeden Benutzer und jede Rechtestufe; Restrisiko: hält ein anderes Programm die Datei kurz offen (Virenscanner), meldet der Bootloader „läuft bereits“ |
| I6 | VS1, A13, A28 | Review: Jede `ArgumentException` wurde zu 400 „Version abgelehnt“, auch interne Fehler (kaputter Index, leerer Basispfad); der Bootloader meldete dann fälschlich „Server lehnt version.txt ab“ und interne Meldungen gingen an den Client | ✅ behoben (`FehlerabbildungTests`): eigener Typ `UngueltigeVersionFehler` im Vertrag, nur der wird 400; Client wirft ihn bei 400, Bootloader fängt nur ihn; alles andere 500 |
| I7 | VC3, A6 | Review: Netzabbruch während des Downloads kommt als `IOException` (`HttpIOException` oder `IOException` mit `SocketException`), nicht als `HttpRequestException`, und landete im Zweig „Datei nicht ersetzbar“ → Abbruch statt Start der installierten Version | ✅ behoben (`NetzwerkfehlerTests`, Tests 15/16): `Netzwerkfehler.Ist` erkennt alle drei Formen; Laden und Ersetzen getrennt behandelt. Echter Test zeigte die Socket-Variante, die das Review nur vermutet hatte |
| I8 | VD2, A18 | Review: Optionen ohne Prüfung; leerer Basispfad fiel erst bei einer Anfrage auf, doppelte App-Namen gar nicht (der erste gewann still) | ✅ behoben (Tests in `StorageRegistrierungTests`, Test 17): `AddOptions().Bind().ValidateOnStart()` mit `DateisystemOptionenPruefung` (Name, Basispfad, Datei nicht leer; Namen eindeutig ohne Groß-/Kleinschreibung) |
| I9 | VC1 | Review: kaputte `bootloader.json` (`JsonException`) oder ungültige Server-URL (`UriFormatException`) → Stacktrace statt sauberem Abbruch | wird noch untersucht |
| I10 | VC2 | Review: Ist eine 400-Antwort kein JSON (Proxy, HTML), wirft der Client `JsonException` statt `UngueltigeVersionFehler` | wird noch untersucht |
| I11 | VC3, A31 | Review: Timeout von 5 s gilt bei `ResponseHeadersRead` nur bis zu den Headern; ein hängender Download blockiert den Bootloader | wird noch untersucht |
| I12 | VC2 | Review: Server-URL mit Pfad ohne abschließenden `/` (`http://host/updater`) verliert mit relativen Routen das letzte Segment (`BaseAddress`-Eigenheit) | wird noch untersucht |
| I13 | VS5 | Review: Abbruch beim Schreiben des Index lässt `versionen.json.tmp` liegen | wird noch untersucht |
| I14 | A30 | Review: `Dateisperre` wertet jede `IOException` (Netzlaufwerk, Pfad zu lang) als „läuft“; genauer wäre nur die Freigabe- bzw. Sperrverletzung (Fehlercode 32/33) | wird noch untersucht |
| I15 | – | Review: `UseHttpsRedirection` und `UseAuthorization` aus der Vorlage ohne Funktion; in Tests werden `JsonDocument` und `ServiceProvider` nicht freigegeben | wird noch untersucht |
