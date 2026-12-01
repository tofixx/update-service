# UpdateService

Bootloader (Client) → UpdateWebService (Server) → IUpdateStorage (Dateisystem / Datenbank).

## Vertrag

| ID | Vorgabe |
|---|---|
| VC1 | Bootloader prüft die installierte Version; liest sie aus einer Versionsdatei, die er selbst anlegt (Tobias) |
| VC2 | fragt den UpdateService nach neueren Versionen |
| VC3 | lädt die neueste Version und kopiert sie auf den Client; prüft vorher die SHA-256 (Tobias) |
| VC4 | startet die App und beendet sich |
| VS1 | `GET /api/apps/{app}/updates?currentVersion=` → 200 `{Version, Größe, SHA-256}` oder 204 (Tobias) |
| VS2 | `GET /api/apps/{app}/versions` (Tobias) |
| VS3 | `GET /api/apps/{app}/versions/{version}/package` (Tobias) |
| VS4 | `POST /api/apps/{app}/versions/{version}` für die Verwaltung (Tobias) – zurückgestellt, erst Durchstich mit Pflichtteil |
| VS5 | `POST /api/apps/refresh` liest die App-Verzeichnisse neu ein und schreibt den JSON-Index (Tobias) – später; Authentifizierung hinzufügen |
| VS6 | UpdateWebService im Container, Basispfad per Volume-Mount (Tobias) – später |
| VD1 | Versionen im Dateisystem oder in relationaler DB, umschaltbar über `IUpdateStorage` |
| VD2 | Auswahl per Konfigurationsschlüssel des UpdateService |
| VD3 | `FilesystemUpdateStorage` umgesetzt und angebunden |
| VQ1 | erst funktionsfähig, Codequalität mindestens an 1–2 Klassen |
| VQ2 | Quellcode vor dem Abschluss an Alex (Mail oder GitHub) |

## Dateispeicher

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

## Annahmen zur Besprechung

✅ entschieden · ❓ offen

| ID | zu | Annahme | |
|---|---|---|---|
| A1 | VC1, VS1 | Versionen werden je Teil als Zahl verglichen (`1.10` > `1.9`) | ✅ |
| A2 | VC1, VS1 | `0` erlaubt, keine führenden Nullen | ✅ |
| A3 | VC1, VS1 | 2 bis 4 Teile | ❓ |
| A4 | VC1, VS1 | fehlende Teile zählen als 0 (`1.0` = `1.0.0`) | ❓ |
| A5 | VC1, VS1 | jeder Teil passt in einen `int` | ❓ |
| A6 | VC1 | Server nicht erreichbar → letzte lokale Version starten | ❓ |
| A7 | VS4 | Verwaltung gehört nicht zum Durchstich | ✅ |
| A8 | VD2 | `UpdateStorage:Provider` ist `Filesystem` oder `Database` (genau so geschrieben); unbekannt oder leer → Start schlägt fehl | ❓ |
| A9 | VD1 | `DatabaseUpdateStorage` nur als Gerüst | ❓ |
| A10 | – | Server hexagonal, Bootloader flach mit testbarer Update-Entscheidung | ❓ |
| A11 | VC1, VS1 | Versionsdatei fehlt → Bootloader legt sie mit `0.0` an (Erstinstallation); Inhalt von Hand änderbar zum Ausprobieren | ✅ |
| A12 | VS1–VS3 | Parameter `app` bleibt, passend zur Ordnerstruktur `<App>/<Version>` | ✅ |
| A13 | VS1, VS3 | ungültige Versionsnummer im Aufruf → `ArgumentException` → 400 | ✅ |
| A14 | VS4 | Version existiert schon → Fehler (409), nie überschreiben | ✅ |
| A15 | VS2 | unbekannte App → leere Liste statt 404 | ✅ |
| A16 | VD3 | `FilesystemUpdateStorage` speichert je App einen JSON-Index (Versionen, Größen, SHA-256) unter `<Basispfad>/versionen.json`; beim Start per Schalter neu eingelesen | ✅ |
| A17 | VD3 | Versionsordner mit ungültigem Namen (`neu`, `01.2`) wird übersprungen | ❓ |
| A18 | VD3 | Apps in `appsettings.json` als Liste `{Name, Basispfad, Datei}`, Paket liegt unter `<Basispfad>/<Version>/<Datei>`; Ordner ohne Datei wird übersprungen | ✅ |
| A19 | VS1–VS3 | App-Name wird in der Liste nachgeschlagen, nie in einen Pfad eingesetzt (Schutz vor `../`) | ✅ |
| A20 | VS1–VS3 | App-Name ohne Unterscheidung von Groß- und Kleinschreibung | ❓ |
| A21 | VD3 | JSON-Index fehlt und Schalter aus → Start ohne Fehler, App liefert eine leere Liste, bis der Index erzeugt ist (Schalter beim nächsten Start oder VS5) | ✅ |
| A22 | VS1, VS2, VC3 | SHA-256 als Hex-Text in Kleinbuchstaben (64 Zeichen) | ❓ |
| A23 | VD3 | konfigurierter Basispfad fehlt → Einlesen schlägt mit Fehler fehl, statt still leer zu bleiben | ❓ |
| A24 | VS1, VS2 | JSON-Felder in camelCase: `version`, `groesse`, `sha256` | ❓ |
