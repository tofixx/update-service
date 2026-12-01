# Architekturregeln

[← README](../README.md)

Neun Regeln als Tests mit NetArchTest. Jede schlägt fehl, sobald jemand eine verbotene Abhängigkeit einbaut.

## Server

[`UpdateWebServiceTests/Architektur/ArchitekturTests.cs`](../UpdateWebServiceTests/Architektur/ArchitekturTests.cs)

| # | Regel | Was sie sichert |
|---|---|---|
| 1 | **Kern** kennt weder Adapter noch Webservice noch Client noch Frameworks (ASP.NET, `Microsoft.Extensions`, HTTP) | Die Fachlogik bleibt frei von Technik, das Herz der hexagonalen Architektur |
| 2 | **Domäne** kennt weder die Anwendungsschicht noch den Vertrag | Die Regeln (Versionsauswahl) hängen von nichts ab, erst die Anwendung übersetzt in den Vertrag |
| 3 | **Adapter** kennt den Webservice und ASP.NET nicht | Abhängigkeiten zeigen nur nach innen, der Speicher weiß nichts von HTTP |
| 4 | **Speicher-Implementierungen** (`FilesystemUpdateStorage`, `DatabaseUpdateStorage`) sind nicht öffentlich | Von außen ist nur `AddUpdateStorage` sichtbar, niemand greift am Port vorbei |
| 5 | **Controller** sprechen nur mit dem Vertrag, nicht mit Kern oder Adapter | Der Controller ist ein dünner Adapter: Er ruft `IUpdateService` und baut die Antwort |
| 6 | **Vertrag** kennt weder Server noch Client noch Frameworks | Der gemeinsame Vertrag bleibt neutral und lässt sich von beiden Seiten nutzen |
| 7 | **Client** kennt keinen Server-Code | Der Bootloader zieht über den Client nichts vom Server mit |

## Bootloader

[`BootloaderTests/ArchitekturTests.cs`](../BootloaderTests/ArchitekturTests.cs)

| # | Regel | Was sie sichert |
|---|---|---|
| 8 | **Bootloader** kennt keinen Server-Code | Client und Server sind nur über Vertrag und HTTP verbunden |
| 9 | **`Updateentscheidung`** kennt weder HTTP noch Dateisystem noch den Client | Die Entscheidung bleibt eine reine Funktion, testbar ohne Netz und Dateien (A10) |

## Nachweis

Testweise wurde der Dateisystem-Speicher `public` gemacht und in der Domäne ein Verweis auf die Anwendung eingebaut: genau Regel 2 und 4 wurden rot, mit dem verursachenden Typ in der Meldung. Danach zurückgesetzt.

Ausführen:

```powershell
dotnet test --filter "FullyQualifiedName~Architektur"
```

Früher gab es eine zehnte Regel („Werte kennen die Regeln nicht“); sie ist mit der Zusammenlegung der Domäne entfallen (siehe [Historie](historie.md)).
