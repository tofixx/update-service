# UpdateService

Bootloader (Client) → UpdateWebService (Server) → IUpdateStorage (Dateisystem / Datenbank).

## Vertrag

| ID | Vorgabe |
|---|---|
| VC1 | Bootloader prüft die installierte Version |
| VC2 | fragt den UpdateService nach neueren Versionen |
| VC3 | lädt die neueste Version und kopiert sie auf den Client; prüft vorher die SHA-256 (Tobias) |
| VC4 | startet die App und beendet sich |
| VS1 | `GET /api/apps/{app}/updates?currentVersion=` → 200 `{Version, Größe, SHA-256}` oder 204 (Tobias) |
| VS2 | `GET /api/apps/{app}/versions` (Tobias) |
| VS3 | `GET /api/apps/{app}/versions/{version}/package` (Tobias) |
| VS4 | `POST /api/apps/{app}/versions/{version}` für die Verwaltung (Tobias) |
| VD1 | Versionen im Dateisystem oder in relationaler DB, umschaltbar über `IUpdateStorage` |
| VD2 | Auswahl per Konfigurationsschlüssel des UpdateService |
| VD3 | `FilesystemUpdateStorage` umgesetzt und angebunden |
| VQ1 | erst funktionsfähig, Codequalität mindestens an 1–2 Klassen |
| VQ2 | Quellcode vor dem Abschluss an Alex (Mail oder GitHub) |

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
| A7 | VS4 | Verwaltung gehört zum Umfang | ❓ |
| A8 | VD2 | unbekannter Speicherwert → Start schlägt fehl | ❓ |
| A9 | VD1 | `DatabaseUpdateStorage` nur als Gerüst | ❓ |
| A10 | – | Server hexagonal, Bootloader flach mit testbarer Update-Entscheidung | ❓ |
