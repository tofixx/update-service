# UpdateService

Bootloader (Client) → UpdateWebService (Server) → IUpdateStorage (Dateisystem / Datenbank).

Gemeinsam für beide Seiten: `Updater.Vertrag` (`IUpdateService`, `UpdateInfo`, `UpdateRouten`, `Pruefsumme`) und `Updater.Client` (typisierter HTTP-Client für `IUpdateService`, nutzt der Bootloader).

**Erster Download des Bootloaders** (Service läuft lokal): http://localhost:5150/api/apps/Bootloader/versions/1.0.0/package

## Vertrag

Quelle: 📄 Aufgabe (PDF) · ✉️ Mail von Alex · 👤 Tobias (eigener Entwurf). Stand: ✅ erfüllt · ◐ teilweise · ⏸ zurückgestellt

| ID | Vorgabe | Quelle | Stand |
|---|---|---|---|
| VA1 | 3-Tier-Anwendung, die das Update der „Sample Application“ übernimmt (ohne deren Quellcode): Client · Server · Storage | 📄 | ✅ |
| VC1 | Bootloader wird vom Endanwender gestartet und prüft die installierte Version. Umsetzung: liest sie aus `version.txt`, die er selbst anlegt (👤, siehe A38) | 📄 👤 | ✅ |
| VC2 | fragt einen entfernten Webservice, ob neuere Versionen vorliegen | 📄 | ✅ |
| VC3 | lädt die neueste Version herunter und kopiert sie auf den Client; zusätzlich SHA-256-Prüfung (👤) | 📄 👤 | ✅ |
| VC4 | startet die App und beendet sich (Debug-Build bleibt offen, A37) | 📄 | ✅ |
| VC5 | Bootloader ist selbst über den UpdateService herunterladbar, als App `Bootloader` über VS1–VS3 | 👤 | ✅ |
| VS0 | Webservice mit technischem Namen UpdateService für Verwaltung und Bereitstellung neuer Versionen, veröffentlicht über einen Serviceendpunkt mit Schnittstelle `IUpdateService`; Entwurf, Technik, Hosting und Protokoll frei. Umsetzung: ASP.NET Core Web API, Projekt `UpdateWebService`, Klasse `UpdateService` | 📄 | ◐ Bereitstellung ✅, Verwaltung nur Refresh (VS5), Hochladen (VS4) zurückgestellt |
| VS1 | `GET /api/apps/{app}/updates?currentVersion=` → 200 `{Version, Größe, SHA-256}` oder 204 | 👤 | ✅ |
| VS2 | `GET /api/apps/{app}/versions` | 👤 | ✅ |
| VS3 | `GET /api/apps/{app}/versions/{version}/package` | 👤 | ✅ |
| VS4 | `POST /api/apps/{app}/versions/{version}` zum Hochladen (Verwaltung) | 👤 | ⏸ erst Durchstich mit Pflichtteil |
| VS5 | `POST /api/apps/{app}/refresh` liest den Ordner der App neu ein, schreibt `versionen.json` und liefert die Versionsliste | 👤 | ✅ ohne Authentifizierung (A34) |
| VS6 | UpdateWebService im Container, Basispfad per Volume-Mount | 👤 | ⏸ später |
| VD1 | Versionen im Dateisystem oder in einer relationalen Datenbank speicherbar, umschaltbar über die Abstraktionsschicht `IUpdateStorage`; nicht gleichzeitig nötig | 📄 | ✅ Dateisystem, Datenbank als Gerüst (A9) |
| VD2 | Wahl des Speichers über einen Konfigurationsschlüssel in der Konfigurationsdatei des UpdateService | 📄 | ✅ `UpdateStorage:Provider` |
| VD3 | `FilesystemUpdateStorage` realisieren und an den UpdateService anbinden | 📄 | ✅ |
| VQ1 | funktionsfähige Lösung unter Berücksichtigung der Eckdaten; gute Codequalität mindestens an 1–2 Klassen | 📄 | ✅ 105 Tests, Ende-zu-Ende mit Probe-App; Test mit der echten SampleApplication von Hand offen |
| VQ2 | Quellcode vor dem abschließenden Austausch (Mail oder GitHub) | ✉️ | ✅ GitHub |

**Abdeckung:** Alle Pflichtvorgaben aus dem PDF sind umgesetzt. Teilweise ist nur die „Verwaltung“ (VS0): neu einlesen ja, Hochladen zurückgestellt. Die Datenbank fordert das PDF nur über die Abstraktion, umgesetzt werden soll ausdrücklich das Dateisystem. Zur Besprechung: Die installierte Version kommt aus `version.txt`, nicht aus der Dateiversion der EXE (A38).

## Dateispeicher (Server)

Jede App hat einen eigenen Basispfad in `appsettings.Development.json`; darunter je Version ein Ordner mit genau der konfigurierten Datei.

```
<Basispfad>                                  aus appsettings, je App
├── versionen.json                           Index, schreibt der Adapter beim Einlesen
├── 1.0.172.5\                               Versionsordner = Versionsnummer
│   └── SampleApplication.exe                <Datei> aus appsettings
├── 1.2.352.32\
│   └── SampleApplication.exe
├── 2.0.577.96\
│   └── SampleApplication.exe
└── 2.0.577.98\
    └── SampleApplication.exe
```

Hier konkret, `<Basisverzeichnis>` ist der gemeinsame Ordner von Repo, SampleApplication und Bootloader (in `appsettings.Development.json` als absoluter Pfad eingetragen):

```
<Basisverzeichnis>\
├── UpdateService\UpdateService\             dieses Repo
├── SampleApplication\SampleApplication\     Basispfad App "SampleApplication" (entpacktes ZIP)
│   ├── versionen.json
│   └── <Version>\SampleApplication.exe
└── Bootloader\                              Basispfad App "Bootloader"
    ├── versionen.json
    └── 1.0.0\Bootloader.exe                 aus dotnet publish (siehe Ausprobieren)
```

`versionen.json` wird geschrieben beim Start (für alle Apps, wenn `UpdateStorage:Dateisystem:BeimStartEinlesen` an ist) und per `POST /api/apps/{app}/refresh` (nur diese App, VS5). Bei jeder Anfrage wird sie nur gelesen. Format:

```json
[
  { "Version": "1.0.172.5",  "Groesse": 546304, "Sha256": "bafc8e405e6ff3c2e623a219b2740453a81ee8866344724038e7ecf741e1be98" },
  { "Version": "2.0.577.98", "Groesse": 546304, "Sha256": "36dd9f0454b1cf7e7f6553b165f217fd9fbdf1cce2e654b3becd73fbce410900" }
]
```

## Auf dem Client

Der Bootloader installiert neben sich selbst:

```
<Ordner mit Bootloader.exe>\
├── Bootloader.exe
├── bootloader.json                          optional: Server, App, Datei, Installationsordner
└── SampleApplication\                       Installationsordner
    ├── version.txt                          installierte Version, von Hand änderbar
    └── SampleApplication.exe
```

## Ablauf Bootloader

```mermaid
flowchart LR
    S([Start]) --> VC1["VC1: Installation prüfen<br/>version.txt, App fehlt / vorhanden / läuft"]
    VC1 --> VC2["VC2: Server fragen (VS1)"]
    VC2 --> E{Entscheidung}
    E -- laden --> VC3["VC3: Paket laden (VS3)<br/>SHA-256 prüfen, Datei tauschen"]
    E -- starten --> VC4["VC4: App starten, beenden"]
    E -- Hinweis / Abbruch --> M([Meldung, Ende])
    VC3 -- Prüfsumme passt --> VC4
    VC3 -- Prüfsumme falsch --> P{installiert?}
    P -- ja --> VC4
    P -- nein --> M
```

Entscheidung (`Updateentscheidung.Entscheide`, im Code als Tabelle gleicher Form):

| Serverantwort ↓ / Installation → | fehlt | vorhanden | läuft |
|---|---|---|---|
| **Update** | laden, starten | laden, starten | Hinweis „bitte schließen“ (I1) |
| **aktuell** | Abbruch | starten | Hinweis „läuft bereits“ (I2) |
| **nicht erreichbar** | Abbruch | starten (A6) | Hinweis „läuft bereits“ (I2) |
| **Version ungültig** | Abbruch (A28) | Abbruch (A28) | Abbruch (A28) |

## Ausprobieren

1. Pfade in `UpdateWebService/appsettings.Development.json` anpassen.
2. Bootloader veröffentlichen: `dotnet publish Bootloader -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o "<Bootloader-Basispfad>\1.0.0"`
3. `UpdateWebService` starten (Profil `http`, Port 5150), Aufrufe in `UpdateWebService.http`.
4. Bootloader herunterladen, z. B. `Invoke-WebRequest http://localhost:5150/api/apps/Bootloader/versions/1.0.0/package -OutFile Bootloader.exe` (im Browser heißt die Datei `package`, dann umbenennen), und starten: legt `SampleApplication\version.txt` mit `0.0` an, lädt 2.0.577.98, prüft die SHA-256, startet die App.
5. `version.txt` ändern (`1.0.172.5`, `abc`) oder den Service stoppen und den Bootloader erneut starten.

## Ende-zu-Ende-Test Bootloader

Stand 2026-12-01, gegen den laufenden UpdateWebService mit einer Probe-App (Kopien von `whoami.exe`, `ping.exe` für „läuft“, `hostname.exe` für falsche Prüfsumme) statt der WPF-App. Die echte SampleApplication testet Tobias von Hand.

| Nr | Fall | Erwartet | Ergebnis |
|---|---|---|---|
| 01 | Erstinstallation | lädt neueste, `version.txt` = neueste, startet, Exit 0 | ✅ |
| 02 | erneut, aktuell | „aktuell“, startet, Exit 0 | ✅ |
| 03 | `version.txt` = ältere Version | lädt neueste, startet | ✅ |
| 04 | `version.txt` = `abc` | Server lehnt ab (400), Abbruch, Exit 1 (A28) | ✅ |
| 05 | `version.txt` = `02.0` | nicht kanonisch, Abbruch, Exit 1 (A2) | ✅ |
| 06 | App-Datei gelöscht | lädt neu (A27) | ✅ |
| 07 | App läuft, Update steht an | Hinweis, lädt nicht, `version.txt` unverändert, Exit 0 (I1) | ✅ |
| 08 | App läuft, aktuell | Hinweis „läuft bereits“, kein zweiter Prozess (I2) | ✅ |
| 09 | Prüfsumme falsch, App installiert | Download verworfen, installierte startet (A29) | ✅ |
| 10 | Prüfsumme falsch, nichts installiert | Abbruch, Exit 1 (A29) | ✅ |
| 11 | Server aus, App installiert | installierte startet (A6) | ✅ |
| 12 | Server aus, nichts installiert | Abbruch mit Grund, Exit 1 (A6) | ✅ |
| 13 | Start im eigenen Konsolenfenster, Debug-Build | Fenster bleibt nach dem Start offen bis Tastendruck (A37) | ✅ |
| 14 | Start im eigenen Konsolenfenster, Release-Build | Bootloader beendet sich nach dem Start (VC4) | ✅ |
| 15 | Netzabbruch während des Downloads (Test-Server bricht nach 1000 von 1 000 000 Bytes ab), App installiert | installierte startet (A6), keine `.download`-Reste (I7) | ✅ |
| 16 | Netzabbruch während des Downloads, nichts installiert | Abbruch mit Grund, Exit 1 (I7) | ✅ |
| 17 | Service-Start mit leerem `Basispfad` | Start schlägt mit `OptionsValidationException` „Basispfad fehlt“ fehl (I8) | ✅ |

## Annahmen zur Besprechung

✅ entschieden · ❓ offen

| ID | zu | Annahme | |
|---|---|---|---|
| A1 | VC1, VS1 | Versionen sind `System.Version`: je Teil als Zahl verglichen (`1.10` > `1.9`) | ✅ |
| A2 | VC1, VS1, VD3 | nur kanonische Schreibweise: `0` erlaubt, keine führenden Nullen, keine Leerzeichen (`02.0`, ` 2.0` → 400); gilt für Aufrufe und Versionsordner (A17) | ✅ |
| A3 | VC1, VS1 | 2 bis 4 Teile (`System.Version`) | ✅ |
| A4 | VC1, VS1 | mehr Teile gelten als neuer: `1.0` < `1.0.0` (`System.Version`) | ✅ |
| A5 | VC1, VS1 | jeder Teil passt in einen `int` (`System.Version`) | ✅ |
| A6 | VC1 | Server nicht erreichbar → letzte lokale Version starten | ❓ |
| A7 | VS4 | Verwaltung gehört nicht zum Durchstich | ✅ |
| A8 | VD2 | `UpdateStorage:Provider` ist `Filesystem` oder `Database` (genau so geschrieben); unbekannt oder leer → Start schlägt fehl | ❓ |
| A9 | VD1 | `DatabaseUpdateStorage` nur als Gerüst | ❓ |
| A10 | – | Server hexagonal, Bootloader flach mit testbarer Update-Entscheidung | ❓ |
| A11 | VC1, VS1 | Versionsdatei fehlt → Bootloader legt sie mit `0.0` an (Erstinstallation); Inhalt von Hand änderbar zum Ausprobieren | ✅ |
| A12 | VS1–VS3 | Parameter `app` bleibt, passend zur Ordnerstruktur `<App>/<Version>` | ✅ |
| A13 | VS1, VS3 | ungültige Versionsnummer im Aufruf → `UngueltigeVersionFehler` (im Vertrag) → 400; jeder andere Fehler → 500 ohne interne Meldung (I6) | ✅ |
| A14 | VS4 | Version existiert schon → Fehler (409), nie überschreiben | ✅ |
| A15 | VS2 | unbekannte App → leere Liste statt 404 | ✅ |
| A16 | VD3 | `FilesystemUpdateStorage` speichert je App einen JSON-Index (Versionen, Größen, SHA-256) unter `<Basispfad>/versionen.json`; beim Start per Schalter neu eingelesen | ✅ |
| A17 | VD3 | Versionsordner mit ungültigem oder nicht kanonischem Namen (`neu`, `01.2`) wird übersprungen (A2) | ✅ |
| A18 | VD3 | Apps in `appsettings.json` als Liste `{Name, Basispfad, Datei}`, Paket liegt unter `<Basispfad>/<Version>/<Datei>`; Ordner ohne Datei wird übersprungen | ✅ |
| A19 | VS1–VS3 | App-Name wird in der Liste nachgeschlagen, nie in einen Pfad eingesetzt (Schutz vor `../`) | ✅ |
| A20 | VS1–VS3 | App-Name ohne Unterscheidung von Groß- und Kleinschreibung | ❓ |
| A21 | VD3 | JSON-Index fehlt und Schalter aus → Start ohne Fehler, App liefert eine leere Liste, bis der Index erzeugt ist (Schalter beim nächsten Start oder VS5) | ✅ |
| A22 | VS1, VS2, VC3 | SHA-256 als Hex-Text in Kleinbuchstaben (64 Zeichen) | ❓ |
| A23 | VD3 | konfigurierter Basispfad fehlt → Einlesen schlägt mit Fehler fehl, statt still leer zu bleiben | ❓ |
| A24 | VS1, VS2 | JSON-Felder in camelCase: `version`, `groesse`, `sha256` | ❓ |
| A25 | VC1 | Installationsordner `<Bootloader-Ordner>\SampleApplication\`, Versionsdatei `version.txt` darin | ❓ |
| A26 | VC1 | Einstellungen (Server, App, Datei, Installationsordner) als Standardwerte im Code, optional `bootloader.json` neben dem Bootloader | ❓ |
| A27 | VC1 | App-Datei fehlt → fragt mit `0.0` wie bei der Erstinstallation | ❓ |
| A28 | VC1 | Server lehnt die Version aus `version.txt` ab (400) → Abbruch mit Hinweis | ❓ |
| A29 | VC3 | Prüfsumme falsch → Download verwerfen, installierte Version starten, sonst Abbruch | ❓ |
| A30 | VC3, VC4 | App läuft schon → Bootloader lädt und startet nichts, sondern zeigt einen Hinweis (Update bitte nach dem Schließen); erkannt daran, dass sich die App-Datei nicht exklusiv öffnen lässt (Dateisperre, I5). Fehlende Schreibrechte gelten nicht als „läuft“; Datei beim Ersetzen trotzdem gesperrt → Abbruch mit Hinweis | ❓ |
| A31 | VC2 | Server antwortet nicht binnen 5 s → gilt als nicht erreichbar | ❓ |
| A32 | VC5 | Bootloader als framework-abhängige Einzeldatei (braucht .NET 10 auf dem Client) | ❓ |
| A33 | VS3 | Download ohne Dateinamen (kein `Content-Disposition`); der Bootloader speichert selbst unter `<Datei>` | ❓ |
| A34 | VS5 | Refresh ohne Authentifizierung (nur für die Probe) | ❓ |
| A35 | VS5 | Refresh für eine nicht konfigurierte App → 404 (anders als VS2, das eine leere Liste liefert) | ❓ |
| A36 | VS3 | Download prüft den Index nicht: jede vorhandene Datei unter `<Basispfad>\<Versionsnummer>\<Datei>` ist über die genaue Versionsnummer abrufbar, auch wenn sie noch nicht eingelesen ist; als Update angeboten (VS1/VS2) wird sie erst nach Refresh oder Neustart | ❓ |
| A37 | VC4 | Nur in der Entwicklung (Debug-Build) bleibt der Bootloader am Ende offen bis zum Tastendruck (nach Start, Hinweis oder Abbruch), damit die Ausgabe lesbar bleibt; ohne Konsole (Eingabe umgeleitet) nie. Der veröffentlichte Release-Build beendet sich immer sofort wie in VC4, Hinweise und Abbruchgründe sind dann nur kurz sichtbar (Tobias) | ✅ |
| A38 | VC1 | Installierte Version kommt aus `version.txt` (zum Ausprobieren von Hand änderbar), nicht aus der Dateiversion der EXE (`FileVersionInfo`, bei der SampleApplication gesetzt). Läuft auseinander, wenn jemand die EXE von Hand tauscht | ❓ |
| A39 | VS5, VD3 | Es läuft höchstens eine Aktualisierung zur Zeit, auch über verschiedene Apps hinweg; eine zweite bekommt sofort 409 und wird nicht eingereiht. Sperren gelten nur innerhalb eines Service-Prozesses | ❓ |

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

## Historie

| Datum | Was | Warum |
|---|---|---|
| 2026-12-01 | `Pruefsumme` nach `Updater.Vertrag`; Adapter und Bootloader rechnen damit | Das Hash-Format (A22) gehört zum Vertrag; vorher zwei Kopien, die auseinanderlaufen konnten |
| 2026-12-01 | `UpdateRouten` im Vertrag, typisierter Client `Updater.Client`; Bootloader nutzt ihn statt eigener URLs und Statuscodes | Routen und Statuscodes nur an einer Stelle; Client-Tests laufen gegen die echte API und fangen Brüche zwischen Server und Bootloader |
| 2026-12-01 | Fehler: Integrationstests zufällig rot. Die Test-Factory lud `appsettings.Development.json` mit, jeder Testhost las den echten Bootloader-Ordner ein, parallele Testklassen schrieben gleichzeitig dieselbe `versionen.json` (und in den echten Ordner). Lösung: Umgebung `Testing` in der Factory, `Testverzeichnis` räumt robust auf | Tests dürfen nur ihre eigenen Temp-Ordner kennen |
| 2026-12-01 | VS5 vorgezogen: `POST /api/apps/{app}/refresh` über neues Interface `IUpdateVerwaltung` im Vertrag, Port `IUpdateStorage.AktualisierenAsync` | Neue Versionen ins Verzeichnis legen und ohne Neustart ausliefern; Verwaltung bleibt vom Bootloader-Vertrag `IUpdateService` getrennt |
| 2026-12-01 | Feedback: eigener Typ `Versionsnummer` durch `System.Version` ersetzt; A1–A5 folgen damit `System.Version`, Versionsordner müssen kanonisch heißen | `System.Version` ist schon vergleichbar, eigener Typ und 25 Tests dafür entfallen; die Grundannahmen bleiben als schmale Tests an Auswahlregel und Service |
| 2026-12-01 | Nur kanonische Versionen: `System.Version` liest `02.0` als `2.0`, wir lassen nur die Schreibweise zu, die `ToString()` wieder erzeugt (`text == version.ToString()`), für Aufrufe (sonst 400) und Versionsordner (sonst übersprungen) | Entscheidung „keine führenden Nullen“ (A2) bleibt gültig; eine Version hat genau eine Schreibweise, sonst passen Index (`2.0`) und Ordnername (`02.0`) nicht zusammen und der Download findet die Datei nicht |
| 2026-12-01 | Feedback: I1 und I2 behoben; Bootloader prüft vorher, ob die App läuft (`Schritt.Beenden`) | Kein Absturz, kein zweiter Start |
| 2026-12-01 | `Program.cs` als Klasse mit `Main`, die den Ablauf VC1–VC4 in fünf Zeilen zeigt | Programmfluss auf einen Blick, Einzelschritte als Methoden |
| 2026-12-01 | I5 behoben: laufende App wird über die Dateisperre erkannt (`Dateisperre.IstGesperrt`), Prozesssuche über `MainModule` entfällt | Funktioniert ohne Sonderrechte und prüft genau das, was fürs Update zählt: ob sich die Datei ersetzen lässt |
| 2026-12-01 | Vertrag um Quelle (PDF, Mail, Tobias) und Stand ergänzt, Pflichtvorgaben aus dem PDF vollständig aufgenommen (VA1, VS0) | Abdeckung der Aufgabe auf einen Blick |
| 2026-12-01 | I4 behoben: zwei Sperren (`SemaphoreSlim`) im Dateisystem-Adapter, eine für die Aktualisierung (zweite → `AktualisierungLaeuftFehler` → 409), eine für Lesen und Tausch des Index; Hashen vorab ohne Sperre, Freigabe immer im `finally` | Kein Dateikonflikt zwischen Refresh und Anfragen; Lesende warten nie auf das Hashen. Test ohne Lese-Sperre nachweislich rot |
| 2026-12-01 | `Updateentscheidung.Entscheide` als Entscheidungstabelle: `switch` über (Serverantwort, Installation), Zustand `Installation { Fehlt, Vorhanden, Laeuft }` statt zwei `bool`, Texte ausgelagert; dieselbe Tabelle und ein Ablaufdiagramm in der README | Jede Zeile ein Fall, Reihenfolge trägt keine versteckte Bedeutung mehr, der unmögliche Zustand „läuft, aber nicht vorhanden“ ist nicht mehr darstellbar |
| 2026-12-01 | Review durch einen zweiten, unabhängigen Agenten auf Eigenbauten statt Framework und auf C#/.NET-Fallstricke; Fehlerbehandlung korrigiert: I6 (`UngueltigeVersionFehler` statt pauschal `ArgumentException`), I7 (Netzwerkfehler auch als `IOException`), I8 (Optionen mit `ValidateOnStart`); kleinere Funde als I9–I15 „wird noch untersucht“ | Ein Eigenbau vom Kaliber `Versionsnummer` war nicht mehr dabei, aber die Ausnahmehierarchie war zweimal tückisch; der echte Netzabbruch-Test fand sogar eine Variante mehr als das Review |
