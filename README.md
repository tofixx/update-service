# UpdateService – Kurzversion

Diese Fassung setzt nur um, was die Aufgabe verlangt, mit so wenig Code wie möglich. Die ausgebaute Fassung mit Annahmen, Issues, Testmatrix und Rückblick liegt auf `master`.

## Anleitung

### Starten

1. Im Projekt `UpdateWebService` in `appsettings.Development.json` den Pfad `UpdateStorage:Path` auf den Ordner mit den Versionen setzen (Aufbau siehe unten).
2. `UpdateWebService` mit dem Profil `http` starten. Der Service läuft auf Port 5150, Beispielaufrufe stehen in `UpdateWebService.http`.
3. `Bootloader` starten. Er prüft die installierte Version, lädt bei Bedarf die neueste und startet danach die App. Installiert wird neben dem Bootloader in `SampleApplication\SampleApplication.exe`.

Was der Bootloader in besonderen Fällen tut:

| Fall | Verhalten |
|---|---|
| App ist schon aktuell | startet sie ohne Download |
| Server nicht erreichbar oder Fehler beim Update | meldet „Update failed“ und startet die installierte Version |
| keine App installiert und kein Update möglich | meldet „No app installed.“ |
| App läuft bereits | meldet das und beendet sich, ohne zu aktualisieren |
| Bootloader läuft bereits | der zweite Start beendet sich sofort |

### Versionen ablegen

Die Versionen liegen im Dateisystem. Jede App hat einen Ordner, darin liegt je Version ein Ordner mit der EXE:

```
<UpdateStorage:Path>                         ohne Eintrag: Ordner des Services
└── SampleApplication                        App-Name, muss unter "Apps" in appsettings.json stehen
    ├── 1.0.172.5\SampleApplication.exe      Ordnername = Version, Datei = <App>.exe
    ├── 1.2.352.32\SampleApplication.exe
    ├── 2.0.577.96\SampleApplication.exe
    └── 2.0.577.98\SampleApplication.exe
```

**Neue Version:** Einen Ordner `<UpdateStorage:Path>\<App>\<Version>` anlegen und die EXE als `<App>.exe` hineinlegen. Als Ordnernamen die Dateiversion der EXE nehmen (Eigenschaften → Details). Ist der Name höher als die Dateiversion, lädt der Bootloader die Version bei jedem Start erneut. Der Service liest die Ordner bei jeder Anfrage, ein Neustart ist nicht nötig.

**Neue App:** Den Ordner `<UpdateStorage:Path>\<App>` anlegen, den Namen unter `"Apps"` in `appsettings.json` eintragen (Groß-/Kleinschreibung wie in der URL) und den Service neu starten.

Gut zu wissen:

- Ordner, deren Name keine Version ist oder in denen `<App>.exe` fehlt, werden übergangen.
- Fehlende Versionsteile zählen als 0, `1.0` gilt also wie `1.0.0.0`.
- Apps, die nicht unter `"Apps"` stehen, bekommen keine Updates (204 bzw. 404).
- Steht unter `UpdateStorage:Path` ein Ordner, den es nicht gibt, startet der Service nicht.

## Was anders ist als auf master

| | master | Kurzversion |
|---|---|---|
| Projekte | 8 | 3 |
| Code (Zeilen ohne Leerzeilen) | 683 | 249 |
| Tests | 124 Tests, 917 Zeilen | 11 Tests, 114 Zeilen |
| abgeleitete Typen | 18 (10 Klassen, 8 Records) | 4 |

### Was die Aufgabe verlangt

| Vorgabe | Umsetzung |
|---|---|
| 3-Tier: Client, Server, Storage | `Bootloader`, `UpdateWebService`, `IUpdateStorage` |
| Bootloader prüft die installierte Version | Dateiversion der EXE, ohne App `0.0` |
| fragt den Webservice nach neueren Versionen | `GET /api/apps/{app}/updates?currentVersion=…` liefert 200 mit `{version}` oder 204 |
| lädt die neueste Version und kopiert sie auf den Client | `GET /api/apps/{app}/versions/{version}/file`, danach Austausch der EXE |
| startet die App und beendet sich | `Process.Start` |
| Webservice über die Schnittstelle `IUpdateService` | `UpdatesController` ruft `IUpdateService` mit `UpdateService` |
| Dateisystem oder Datenbank über `IUpdateStorage` | `FilesystemUpdateStorage`, `DatabaseUpdateStorage` (nicht umgesetzt, nur Entwurf) |
| Auswahl über einen Konfigurationsschlüssel | `UpdateStorage:Provider` mit `Filesystem` oder `Database` |
| `FilesystemUpdateStorage` umsetzen | liest bei jeder Anfrage `<Path>\<App>\<Version>\<App>.exe` |


### Was auf master zu viel war

| auf master | warum es hier fehlt |
|---|---|
| eigene Projekte für Kern, Adapter, Vertrag und Client, Architekturtests | Bei dieser Größe reichen Ordner und Namespaces. |
| Index `versionen.json`, Hintergrunddienst zum Einlesen, Refresh-Route, zwei Sperren | Der Speicher liest die Ordner bei jeder Anfrage. Dadurch gibt es keinen geteilten Zustand, der abgesichert werden muss. |
| typisierter Client `UpdateServiceClient` | Der Bootloader braucht nur zwei HTTP-Aufrufe. |
| Entscheidungstabelle mit `Serverantwort` und `Schritt` (8 Records), Erkennung der laufenden App über eine Dateisperre | Der Ablauf ist linear. Eine laufende App erkennt der Bootloader einfacher am Prozessnamen. |
| SHA-256-Prüfsumme und Größe | Nicht verlangt. |
| eigene Fehlertypen, ProblemDetails, Optionsprüfung, OpenAPI | Der Controller bindet `Version` selbst, `[ApiController]` antwortet bei Fehlern mit 400. Pfad und Apps werden beim Start geprüft. |
| `bootloader.json`, Konsole offen halten, Bootloader als Download | Nicht verlangt. Server und App sind Konstanten im Bootloader. |

## Danke fürs Review

Danke für das Review! Die Punkte unten sind daraus entstanden und alle umgesetzt.

## Punkte aus dem Review

| Punkt | Lösung |
|---|---|
| `System.Version` speichert fehlende Teile als -1. Dadurch gilt 1.0 < 1.0.0, und eine installierte 1.0 bekam 1.0.0.0 angeboten. | Vor dem Vergleich zählen fehlende Teile als 0. Zurückgegeben wird die gespeicherte Version unverändert. |
| `HttpClient.Timeout` gilt bei `GetStreamAsync` nur bis zu den Headern. Stockt der Server danach, hängt der Download (gemessen). | Bewusst ohne Frist, damit große oder langsame Downloads nicht abbrechen. Ein hängender Download endet mit dem Schließen der Konsole. Statt 5 s gilt der Standard-Timeout von 100 s, damit Haltepunkte im Service möglich sind. |
| Nach einem Fehler blieb eine halbe `.download`-Datei liegen. | Sie wird im `finally` gelöscht. Der feste Name sorgt dafür, dass der nächste Download eine liegengebliebene Datei überschreibt. |
| Der App-Name aus der URL ging ungeprüft in den Dateipfad. Mit `..\` ließen sich Ordner außerhalb des Speichers abfragen (gemessen). | Nur Apps aus der Liste `"Apps"` in `appsettings.json` werden bedient. |
| Eine Antwort ohne JSON oder mit ungültiger Version brachte den Bootloader zum Absturz. | Die Version wird als `Version` gelesen. Fehlt sie oder ist sie `null`, gilt das als kein Update. |
| Zwei gleichzeitig gestartete Bootloader konnten sich beim Download stören. | Ein benannter Mutex lässt nur einen laufen. |
| Lief die App, scheiterte der Austausch erst nach dem Download, danach startete eine zweite Instanz. | Der Bootloader prüft vorher den Prozessnamen und beendet sich mit Hinweis. |
| Die Endpunkte prüften die Version selbst mit `Version.TryParse`. | Der Controller nimmt `Version` als Parameter, `[ApiController]` antwortet selbst mit 400. |
| Ein leerer `UpdateStorage:Path` wurde still gegen das Arbeitsverzeichnis aufgelöst, die Antwort war immer 204. | Ohne Eintrag gilt der Ordner des Services, ein nicht vorhandener Ordner verhindert den Start. |
| Der Bootloader fing nur fünf ausgewählte Ausnahmen ab. | Er fängt jeden Fehler beim Update ab, meldet „Update failed“ und startet die installierte App. |
| Deutsche Bezeichner | Code auf Englisch. |
| Kurze Namen wie `IsAllowed`, `Pad`, `DownloadAsync` | Längere Namen, wo es hilfreich ist: `IsWhitelisted`, `WithMissingPartsAsZero`, `DownloadAndReplaceAppAsync` |

## Meine Regeln daraus

1. Nur bauen, was die Aufgabe verlangt. Jeder Baustein lässt sich auf eine Vorgabe zurückführen.
2. Bordmittel vor Eigenbau.
3. Implementierungen liegen hinter Interfaces und kennen keine Frameworks. Bei dieser Größe reichen Ordner und Namespaces.
4. Nur Gefordertes testen, und ein Test muss die echte Funktion belegen. Den Ende-zu-Ende-Test mache ich von Hand.
5. Code auf Englisch, außer bei Fachbegriffen. 
6. Lesbar statt kurz: einfache if-Abfragen statt switch-Ausdrücke. `?.` und `new()` sind in Ordnung, lange Ausdrücke stehen auf mehreren Zeilen.
7. Wird im `return` ein Wert berechnet, kommt er zuerst in eine Variable mit sprechendem Namen (`var newest = …; return newest;`). Reine Wrapper wie `Task.FromResult<Stream?>(null)` werden direkt zurückgegeben.
8. Namen sagen, was eine Methode tut, auch ihre Nebenwirkungen. Genau geht vor lang. Public Namen sind vollständig, private so genau, dass die Aufrufstelle ohne Nachschauen verständlich ist, muss aber zum generischen Interface passen.
9. Kommentare sind einzeilig und stehen nur dort, wo Unsicherheit bleibt, fremdes Verhalten überrascht oder eine eigene Entscheidung begründet wird.
10. Fremde Implementierungen verstehen und absichern: Verhalten und Parameter externer Aufrufe nachlesen, mit Test oder Kommentar festhalten.
11. Konkrete Implementierungen zuerst prüfen und umsetzen Strukturfragen danach angehen --> KISS, YAGNI
