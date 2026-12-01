# Ablage auf Server und Client

[← README](../README.md)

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
    ├── 1.0.0\Bootloader.exe                 erste Fassung (liest version.txt)
    └── 1.1.0\Bootloader.exe                 liest die Dateiversion (A38), aus dotnet publish (siehe Ausprobieren)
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
    └── SampleApplication.exe                installierte Version = Dateiversion der EXE (A38)
```
