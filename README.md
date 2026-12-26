# TextGrab

Schlankes OCR-Tool für Windows 10/11: Text aus Screenshots erkennen und direkt in die Zwischenablage kopieren. Läuft als Symbol im Infobereich (Tray) und wird per globalen Shortcuts gesteuert.

## Features
- Tray-Symbol mit Menü (Linksklick = Bereich markieren)
- Frei konfigurierbare globale Shortcuts, beliebig viele:
  - **Bereich markieren** → Text kopieren
  - **Bereich markieren** → Text als eine Zeile kopieren
  - **Bereich mit Vorschau**: markieren → Fenster mit erkanntem Text, dort Text markieren und Auswahl oder alles kopieren
  - **Hauptfenster**: Bilder und PDFs öffnen (auch per Drag & Drop oder aus der Zwischenablage), Bereich mit der Maus markieren → Text erscheint rechts
  - **Gesamten Bildschirm** (alle Monitore) scannen
  - **Aktives Fenster** scannen
  - Einstellungen öffnen
- Mehrere Monitore & High-DPI
- Autostart mit Windows (optional), OCR-Sprache wählbar
- Offline, keine Telemetrie
- Modernes Design mit **Hell-, Dunkel- und System-Modus** (umschaltbar in den Einstellungen und im Tray-Menü)

## Warum C# / .NET 8?
Windows bringt eine eigene OCR-Engine mit (`Windows.Media.Ocr`). TextGrab nutzt sie direkt – keine mitgelieferten Modelle, keine Python-/Tesseract-Abhängigkeit. Globale Shortcuts via `RegisterHotKey` (kein Hook, kein Polling). Im Leerlauf bleibt die App praktisch bei 0 % CPU und wenigen MB RAM.

## Standard-Shortcuts
| Shortcut | Aktion |
|---|---|
| Strg+Umschalt+X | Bereich markieren & kopieren |
| Strg+Umschalt+P | Bereich markieren mit Vorschaufenster |
| Strg+Umschalt+O | Hauptfenster (Bilder/PDFs) öffnen |
| Strg+Umschalt+L | Bereich als eine Zeile |
| Strg+Umschalt+F | Ganzer Bildschirm |
| Strg+Umschalt+W | Aktives Fenster |

Ändern/hinzufügen: Tray-Symbol → *Einstellungen*. Die Konfiguration liegt in `%AppData%\TextGrab\settings.json`.

## Bauen
Voraussetzung: [.NET 8 SDK](https://dotnet.microsoft.com/download) unter Windows.

```powershell
dotnet run --project src/TextGrab
# Release-Build (einzelne EXE, bringt .NET mit – keine Installation nötig):
dotnet publish src/TextGrab -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o publish
```
Die GitHub-Action `.github/workflows/build.yml` baut die EXE automatisch.

## OCR-Sprachen
Erkannt werden die in Windows installierten Sprachen (Einstellungen → Zeit & Sprache → Sprache → Sprachpaket mit „Texterkennung“). 

## Projektstruktur
```
src/TextGrab/
  Program.cs            Einstiegspunkt (Single-Instance)
  TrayApp.cs            Tray-Icon, Menü, Ablauf der Aktionen
  HotkeyManager.cs      Globale Shortcuts
  ScreenCapture.cs      Screenshot / aktives Fenster
  RegionSelector.cs     Overlay zum Markieren
  OcrService.cs         Windows-OCR-Anbindung
  DocumentLoader.cs     Bilder und PDFs laden
  MainForm.cs           Hauptfenster (Bilder/PDFs)
  PreviewForm.cs        Vorschaufenster für erkannten Text
  Theme.cs              Farbpaletten (Hell/Dunkel/System) & UI-Komponenten
  Settings.cs           Konfiguration (JSON)
  SettingsForm.cs       Einstellungs-GUI
  HotkeyCaptureDialog.cs Shortcut-Aufnahme
```

## Lizenz
MIT
