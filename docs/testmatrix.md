# Ende-zu-Ende-Test Bootloader

[← README](../README.md)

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
| 18 | Abbruch im eigenen Konsolenfenster, Release-Build | Fenster bleibt offen bis Tastendruck, Grund lesbar (A37) | ✅ |
