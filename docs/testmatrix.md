# Ende-zu-Ende-Test Bootloader

[← README](../README.md)

Stand 2026-12-01, gegen den laufenden UpdateWebService mit einer Probe-App (Kopien von `whoami.exe`, `ping.exe` für „läuft“, `hostname.exe` für falsche Prüfsumme) statt der WPF-App. Nach der Umstellung auf die Dateiversion (A38) wurden 01–03, 06–08, 11 und 12 mit einer eigenen Probe-Konsolen-App wiederholt, veröffentlicht als Einzeldatei mit Dateiversion `1.0.0.0` und `2.0.0.0`. Die echte SampleApplication testet Tobias von Hand.

| Nr | Fall | Erwartet | Ergebnis |
|---|---|---|---|
| 01 | Erstinstallation | lädt neueste, Dateiversion der App = neueste, startet, Exit 0, keine `version.txt` | ✅ |
| 02 | erneut, aktuell | „aktuell“, startet, Exit 0 | ✅ |
| 03 | ältere EXE installiert (Dateiversion `1.0.0.0`) | lädt neueste, startet | ✅ |
| 04 | ~~`version.txt` = `abc`~~ | entfällt mit A38: Dateiversion ist immer gültig | – |
| 05 | ~~`version.txt` = `02.0`~~ | entfällt mit A38: Dateiversion ist immer kanonisch | – |
| 06 | App-Datei gelöscht | lädt neu (A11) | ✅ |
| 07 | App läuft, Update steht an | Hinweis, lädt nicht, EXE unverändert, Exit 0 (I1) | ✅ |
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
| 18 | Abbruch im eigenen Konsolenfenster, Release-Build | Fenster bleibt offen bis Tastendruck, Grund lesbar (A37) | ✅ |
