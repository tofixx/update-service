# Annahmen zur Besprechung

[← README](../README.md)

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
| A11 | VC1, VS1 | App-Datei fehlt → Bootloader fragt mit `0.0` (Erstinstallation) | ✅ |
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
| A25 | VC1 | Installationsordner `<Bootloader-Ordner>\SampleApplication\` | ❓ |
| A26 | VC1 | Einstellungen (Server, App, Datei, Installationsordner) als Standardwerte im Code, optional `bootloader.json` neben dem Bootloader | ❓ |
| A27 | VC1 | entfällt, in A11 aufgegangen (App-Datei fehlt → `0.0`) | ✅ |
| A28 | VC1 | Server lehnt die Dateiversion ab (400) → Abbruch mit Hinweis; mit der Dateiversion praktisch nicht mehr erreichbar, weil `FileVersionInfo` immer vier kanonische Teile liefert | ❓ |
| A29 | VC3 | Prüfsumme falsch → Download verwerfen, installierte Version starten, sonst Abbruch | ❓ |
| A30 | VC3, VC4 | App läuft schon → Bootloader lädt und startet nichts, sondern zeigt einen Hinweis (Update bitte nach dem Schließen); erkannt daran, dass sich die App-Datei nicht zum Schreiben öffnen lässt (Windows-Fehler 32/33, Dateisperre, I5, I14). Fehlende Schreibrechte gelten nicht als „läuft“; Datei beim Ersetzen trotzdem gesperrt → Abbruch mit Hinweis | ❓ |
| A31 | VC2 | Server antwortet nicht binnen 5 s → gilt als nicht erreichbar | ❓ |
| A32 | VC5 | Bootloader als framework-abhängige Einzeldatei (braucht .NET 10 auf dem Client) | ❓ |
| A33 | VS3 | Download ohne Dateinamen (kein `Content-Disposition`); der Bootloader speichert selbst unter `<Datei>` | ❓ |
| A34 | VS5 | Refresh ohne Authentifizierung (nur für die Probe) | ❓ |
| A35 | VS5 | Refresh für eine nicht konfigurierte App → 404 (anders als VS2, das eine leere Liste liefert) | ❓ |
| A36 | VS3 | Download prüft den Index nicht: jede vorhandene Datei unter `<Basispfad>\<Versionsnummer>\<Datei>` ist über die genaue Versionsnummer abrufbar, auch wenn sie noch nicht eingelesen ist; als Update angeboten (VS1/VS2) wird sie erst nach Refresh oder Neustart | ❓ |
| A37 | VC4 | Bei einem **Abbruch** bleibt die Konsole immer offen bis zum Tastendruck, auch im Release-Build, damit der Grund lesbar bleibt. Nach Start oder Hinweis bleibt sie nur in der Entwicklung (Debug-Build) offen; der veröffentlichte Release-Build beendet sich dann sofort wie in VC4. Ohne Konsole (Eingabe umgeleitet) wird nie gewartet (Tobias) | ✅ |
| A38 | VC1 | Installierte Version ist die Dateiversion der EXE (`FileVersionInfo`, vier Teile wie `2.0.577.98`), keine eigene `version.txt` mehr. Versionsordner auf dem Server sollten deshalb vierteilig heißen (sonst greift A4: `2.0` < `2.0.0.0`). Ohne Versionsressource liefert Windows `0.0.0.0`, dann wird geladen (Tobias) | ✅ |
| A39 | VS5, VD3 | Es läuft höchstens eine Aktualisierung zur Zeit, auch über verschiedene Apps hinweg; eine zweite bekommt sofort 409 und wird nicht eingereiht. Sperren gelten nur innerhalb eines Service-Prozesses | ❓ |
