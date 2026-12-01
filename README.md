# UpdateService – Application Updater

Bootloader (Client) → UpdateWebService (Server) → `IUpdateStorage` (Dateisystem / Datenbank). Außen 3-Tier, innen hexagonal: Der Kern kennt weder ASP.NET noch Dateipfade. Gemeinsam für Server und Bootloader sind nur der Vertrag (`Updater.Vertrag`) und ein typisierter Client (`Updater.Client`). 124 Tests, testgetrieben gebaut.

**Erster Download des Bootloaders** (Service läuft lokal): http://localhost:5150/api/apps/Bootloader/versions/1.1.0/package

## Kernfunktionen

Quelle: 📄 Aufgabe (PDF) · ✉️ Mail von Alex · 👤 Tobias (eigener Entwurf). Stand: ✅ erfüllt · ◐ teilweise · ⏸ zurückgestellt

| ID | Vorgabe | Quelle | Stand |
|---|---|---|---|
| VA1 | 3-Tier-Anwendung, die das Update der „Sample Application“ übernimmt (ohne deren Quellcode): Client · Server · Storage | 📄 | ✅ |
| VC1 | Bootloader wird vom Endanwender gestartet und prüft die installierte Version (Dateiversion der EXE, A38) | 📄 👤 | ✅ |
| VC2 | fragt einen entfernten Webservice, ob neuere Versionen vorliegen | 📄 | ✅ |
| VC3 | lädt die neueste Version herunter und kopiert sie auf den Client; zusätzlich SHA-256-Prüfung | 📄 👤 | ✅ |
| VC4 | startet die App und beendet sich | 📄 | ✅ |
| VC5 | Bootloader ist selbst über den UpdateService herunterladbar (als App `Bootloader`) | 👤 | ✅ |
| VC6 | Bootloader aktualisiert sich selbst 😉 (Vorschlag, siehe [Rückblick](docs/rueckblick.md#vorschlag-bootloader-aktualisiert-sich-selbst)) | 👤 | ⏸ |
| VC7 | Start mit Parametern: bestimmte Version (`--version 1.2.352.32`) und Schalter für das automatische Update (`--auto-update false`); einfachere Alternative zu Index, Sperren und Refresh auf dem Server (Vorschlag, siehe [Rückblick](docs/rueckblick.md#vorschlag-start-mit-version-und-schalter-für-auto-update)) | 👤 | ⏸ |
| VS0 | Webservice UpdateService für Verwaltung und Bereitstellung neuer Versionen über die Schnittstelle `IUpdateService`; Technik frei (hier ASP.NET Core Web API) | 📄 | ✅ Bereitstellung über VS1–VS3; Verwaltung: Versionen im Speicher ablegen und per Refresh (VS5) einlesen, Hochladen über die API (VS4) optional |
| VS1 | `GET /api/apps/{app}/updates?currentVersion=` → 200 `{version, groesse, sha256}` oder 204 | 👤 | ✅ |
| VS2 | `GET /api/apps/{app}/versions` | 👤 | ✅ |
| VS3 | `GET /api/apps/{app}/versions/{version}/package` | 👤 | ✅ |
| VS4 | `POST /api/apps/{app}/versions/{version}` zum Hochladen | 👤 | ⏸ |
| VS5 | `POST /api/apps/{app}/refresh` liest den Ordner einer App neu ein | 👤 | ✅ |
| VD1 | Versionen im Dateisystem oder in einer relationalen Datenbank, umschaltbar über `IUpdateStorage` | 📄 | ✅ Dateisystem, Datenbank als Gerüst |
| VD2 | Wahl des Speichers über einen Konfigurationsschlüssel (`UpdateStorage:Provider`) | 📄 | ✅ |
| VD3 | `FilesystemUpdateStorage` realisieren und anbinden | 📄 | ✅ |
| VQ1 | funktionsfähige Lösung, gute Codequalität | 📄 | ✅ Test mit der echten SampleApplication von Hand offen |
| VQ2 | Quellcode vor dem abschließenden Austausch (Mail oder GitHub) | ✉️ | ✅ |

**Abdeckung:** Alle Pflichtvorgaben aus dem PDF sind umgesetzt. „Verwaltung“ lege ich so aus, dass der Service die abgelegten Versionen einliest und verwaltet (VS5); ein Hochladen über die API verlangt das PDF nicht ausdrücklich (VS4, optional). Die Datenbank verlangt das PDF nur über die Abstraktion, umgesetzt werden soll ausdrücklich das Dateisystem.

## Ablauf Bootloader

```mermaid
flowchart LR
    S([Start]) --> VC1["VC1: Installation prüfen<br/>Dateiversion, App fehlt / vorhanden / läuft"]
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

Entscheidung (`Updateentscheidung.Entscheide`, im Code als Folge einfacher Abfragen: Version ungültig → App läuft → Update → App vorhanden → sonst Abbruch):

| Serverantwort ↓ / Installation → | fehlt | vorhanden | läuft |
|---|---|---|---|
| **Update** | laden, starten | laden, starten | Hinweis „bitte schließen“ |
| **aktuell** | Abbruch | starten | Hinweis „läuft bereits“ |
| **nicht erreichbar** | Abbruch | starten | Hinweis „läuft bereits“ |
| **Version ungültig** | Abbruch | Abbruch | Abbruch |

## Speicher

Jede App hat einen eigenen Basispfad (`appsettings.Development.json`), darunter je Version ein Ordner mit der konfigurierten Datei. Die Versionsordner heißen kanonisch wie `System.Version.ToString()` (keine führenden Nullen). Der Index `versionen.json` (Version, Größe, SHA-256) entsteht beim Start oder per Refresh.

```
<Basispfad>
├── versionen.json
├── 1.0.172.5\SampleApplication.exe
├── 1.2.352.32\SampleApplication.exe
├── 2.0.577.96\SampleApplication.exe
└── 2.0.577.98\SampleApplication.exe
```

## Ausprobieren

1. Pfade in `UpdateWebService/appsettings.Development.json` anpassen.
2. Bootloader veröffentlichen: `dotnet publish Bootloader -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -p:DebugType=none -o "<Bootloader-Basispfad>\1.1.0"` (je Veröffentlichung eine neue Versionsnummer in `Bootloader.csproj`, I3)
3. `UpdateWebService` starten (Profil `http`, Port 5150), Aufrufe in `UpdateWebService.http`.
4. Bootloader herunterladen (`Invoke-WebRequest http://localhost:5150/api/apps/Bootloader/versions/1.1.0/package -OutFile Bootloader.exe`) und starten: Ohne installierte App fragt er mit `0.0`, lädt 2.0.577.98, prüft die SHA-256 und startet die App.
5. Eine ältere `SampleApplication.exe` (z. B. aus `1.0.172.5`) in den Installationsordner kopieren, die App offen lassen oder den Service stoppen und den Bootloader erneut starten.

## Offen

- **Security-Review** fehlt (Refresh ohne Authentifizierung, HTTP, Prüfsumme ohne Signatur), ebenso **Rate-Limiting** und **Caching** der Versionen.
- **Zur Besprechung:** offene Annahmen (❓), kleinere Funde aus dem Review (I9–I15, „wird noch untersucht“) und der nicht kanonische Ordner `1.002.352.32` (I16).
- **Rückblick:** wo ich nicht YAGNI war, was raus kann, Fragen fürs Gespräch: [docs/rueckblick.md](docs/rueckblick.md)

## Weitere Unterlagen

| Datei | Inhalt |
|---|---|
| [docs/rueckblick.md](docs/rueckblick.md) | Rückblick: Aufwand, KI-Einsatz, Fragen fürs Abschlussgespräch |
| [docs/architektur.md](docs/architektur.md) | die neun Architekturregeln (NetArchTest) und was sie sichern |
| [docs/annahmen.md](docs/annahmen.md) | alle Annahmen A1–A39 mit Status |
| [docs/issues.md](docs/issues.md) | offene Punkte und bekannte Issues I1–I15 |
| [docs/testmatrix.md](docs/testmatrix.md) | Ende-zu-Ende-Test des Bootloaders (18 Fälle) |
| [docs/ablage.md](docs/ablage.md) | Ablage auf Server und Client, Format von `versionen.json` |
| [docs/historie.md](docs/historie.md) | Entscheidungen und Änderungen mit Begründung |
