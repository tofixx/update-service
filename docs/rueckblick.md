# Rückblick fürs Abschlussgespräch

[← README](../README.md)

Ehrliche Einordnung nach dem Durchstich: Struktur und Tests waren mir wichtig, dabei war ich nicht ganz YAGNI. Die Punkte unten nehme ich ins Gespräch mit.

## Was raus kann

Bereits entfernt:

| Stelle | Befund |
|---|---|
| `UpdateRouten.AktualisierenFuer` | toter Code, nie aufgerufen |
| `Pruefsumme.Berechne(byte[])` | Test-Code im Vertrag, nur vom Test-Fake genutzt; der Fake rechnet den Hash jetzt selbst |
| Aufteilung `Domaene/Werte` + `Domaene/Regeln` | eigene Namespaces und eine Architekturregel für zwei Typen mit 2 und 7 Zeilen; jetzt ein Ordner `Domaene` |
| drei doppelte Tests | Index als JSON geschrieben, Hash-Format im Adapter, Apps aus der Konfiguration gelesen: jeweils schon durch andere Tests belegt |

Bewusst geblieben: `IUpdateVerwaltung` (eine Methode, nur der Controller nutzt sie). In `IUpdateService` müsste auch der Client im Bootloader den Refresh umsetzen; das wäre mehr Code statt weniger.

## Wo der Architekturaufwand zu hoch ist (nicht YAGNI)

**Gegenprobe im Branch `kurzversion`:** nur die Grundanforderungen aus dem PDF, 3 statt 8 Projekte, 177 statt 683 Zeilen Code, 6 statt 124 Tests. Von 13 Ableitungen (Interfaces, Basisklassen, abgeleitete Records) bleiben 3, genau die, die das PDF nennt (`IUpdateStorage` zweimal, `IUpdateService`); Gegenüberstellung in der README des Branches.

- **8 Projekte für rund 600 Zeilen Code** (Vertrag, Client, Kern, Adapter, Webservice, Bootloader, 2 × Tests). Für die Probe hätten Server, Bootloader und Tests gereicht, mit Ordnern statt Projekten; die Architekturtests sichern die Regeln auch dann.
- **Mehr Tests als Code:** rund 900 Testzeilen für 600 Zeilen Code. Dieselben Fälle wurden teils auf drei Ebenen geprüft (Service, API, Client); neun doppelte sind gestrichen. Was übrig ist, belegt je eine Vorgabe, Annahme oder ein Issue.
- **JSON-Index mit zwei Sperren, `.tmp`-Tausch, Hintergrunddienst und Refresh-Route für vier Dateien à 500 KB.** Bei jeder Anfrage direkt zu hashen wäre schnell genug gewesen und hätte I4 gar nicht erst entstehen lassen.
- **Alternative zur Infrastruktur: Steuerung am Client (VC7).** Vieles vom Server-Aufwand diente dem Ausprobieren und Steuern: Refresh ohne Neustart, Index, Sperren (früher auch eine `version.txt` zum Ändern von Hand, jetzt durch die Dateiversion ersetzt). Einfacher wäre es gewesen, den Bootloader mit `--version` (gezielt eine Version, auch zurück) und `--auto-update false` (ohne Serverabfrage) zu starten und den Server zustandslos je Anfrage hashen zu lassen. Das ist weniger Code, kein geteilter Zustand, keine Sperren, und es lässt sich ohne Server-Eingriff testen.
- **Zehn Architekturregeln** für diese Größe sind viel; sie kosten aber wenig und zeigen die Absicht.

## Was ich für angemessen halte

- Port `IUpdateStorage` mit Dateisystem-Adapter und Datenbank-Gerüst (von der Aufgabe verlangt).
- Gemeinsamer Vertragstest für Fake und Dateisystem.
- `Main` in fünf Zeilen und die Entscheidung im Bootloader als Folge einfacher Abfragen (fehlt / vorhanden / läuft × Serverantwort), alle zwölf Fälle getestet.
- Nur kanonische Versionen (`text == version.ToString()`), damit Ordner, Index und URL dieselbe Schreibweise haben.
- Erkennung der laufenden App über die Dateisperre der EXE.

## Erkenntnisse zum KI-Einsatz

- **KI baut gern selbst, was das Framework schon kann.** Deutlichstes Beispiel: eigener Typ `Versionsnummer` statt `System.Version`; im Feedback richtig erkannt.
- **KI neigt zu viel Robustheit und Infrastruktur** (Index, Sperren, viele Projekte). Ohne klare Anforderungen wird schnell „vorsorglich“ gebaut.
- **Gegenmittel, die gewirkt haben:** Annahmen ausdrücklich machen und mit Tests verknüpfen (Traits), ein zweiter, unabhängiger Review-Agent, und echte Ende-zu-Ende-Tests. Der echte Netzabbruch zeigte eine Fehlervariante (`IOException` mit `SocketException`), die selbst das Review nur vermutet hatte.

## Fragen an Alex

- **Was würdest du an meiner Stelle anders machen?**
- Wie viel Struktur erwartet ihr bei einer Aufgabe dieser Größe, und wo war es dir zu viel?
- Größe, Last, Anzahl der Clients: Braucht es Index und Caching überhaupt?
- Server: Version aus dem Ordnernamen oder wie der Bootloader aus der Dateiversion der EXE (I16, `1.002.352.32`)?
- Wie wichtig ist die Verwaltung, also das Hochladen neuer Versionen (VS4)?
- Soll sich der Bootloader selbst aktualisieren? Braucht es eine Signatur statt nur einer Prüfsumme?

## Vorschlag: Bootloader aktualisiert sich selbst

Der Bootloader liegt schon als eigene App `Bootloader` auf dem Server (VC5). Damit kann er sich mit denselben Bausteinen selbst aktualisieren, ohne neue Route:

1. Eigene Version lesen (Assembly- bzw. Dateiversion der laufenden EXE) und per VS1 für die App `Bootloader` fragen.
2. Neuere Version per VS3 laden und die SHA-256 prüfen, wie bei der App.
3. Die laufende EXE lässt sich unter Windows nicht überschreiben, aber umbenennen: `Bootloader.exe` → `Bootloader.old.exe`, die neue Datei als `Bootloader.exe` ablegen.
4. Den neuen Bootloader starten und sich beenden; der neue löscht beim Start `Bootloader.old.exe` und macht mit der App weiter.

Voraussetzung: je Veröffentlichung eine neue Versionsnummer (I3). Offene Fragen: Was passiert, wenn der neue Bootloader nicht startet (zurück auf `.old`)? Selbst-Update vor oder nach dem App-Update? Und spätestens hier braucht es eine Signatur der Pakete, sonst tauscht ein manipulierter Server den Updater selbst aus.

## Vorschlag: Start mit Version und Schalter für Auto-Update

Optional über Kommandozeile (oder gleichnamig in `bootloader.json`):

| Aufruf | Verhalten |
|---|---|
| `Bootloader.exe` | wie heute: neueste Version prüfen, ggf. laden, starten |
| `Bootloader.exe --auto-update false` | nicht beim Server fragen, installierte Version starten (z. B. offline oder beim Testen) |
| `Bootloader.exe --version 1.2.352.32` | genau diese Version installieren und starten, auch ein Downgrade; ist sie schon installiert, nur starten |

Einbau in die bestehende Struktur:

- `Einstellungen` liest die beiden Werte zusätzlich aus `args` (Kommandozeile vor `bootloader.json` vor Standard).
- Für eine bestimmte Version holt der Bootloader Größe und SHA-256 über VS2 (`versions`) statt VS1 und lädt dann wie bisher per VS3; die Prüfsumme gilt also auch hier.
- Die Entscheidungstabelle bekommt eine weitere Eingabe „Modus“ (neueste / bestimmte Version / kein Update); die Zeilen bleiben lesbar, neue Fälle werden als neue Zeilen sichtbar.
- Offene Fragen: Darf ein Downgrade überhaupt erlaubt sein? Bleibt eine festgelegte Version beim nächsten Start ohne Parameter erhalten oder wird wieder aktualisiert? Ungültige oder unbekannte Version → Abbruch mit Hinweis.

## Mit mehr Zeit

- Projekte zusammenlegen, Index streichen, solange keine Last bekannt ist.
- Security-Review: Authentifizierung für den Refresh, HTTPS, Signatur der Pakete, Rate-Limiting.
- Den Test mit der echten SampleApplication automatisieren.
