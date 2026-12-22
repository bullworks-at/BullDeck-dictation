# Dictation für BullDeck

*[English version](README.en.md)*

Ein Plugin im **Stream-Deck-Plugin-Format** für [BullDeck](https://github.com/bullworks-at/bulldeck) und OpenDeck (Windows). Solange du die Taste gedrückt hältst, läuft das **Diktieren von Windows**, und der gesprochene Text erscheint dort, wo gerade der Cursor steht: in Word, im Mailprogramm, im Browser, in Teams usw.

**Läuft nur unter Windows** (10/11).

| Aktion | Was sie macht | Was die Taste zeigt |
|---|---|---|
| **Diktieren** | gedrückt halten → Windows hört zu, loslassen → Diktieren endet (wahlweise: drücken startet, nochmal drücken beendet) | Mikrofon mit Textzeilen; beim Zuhören roter Hintergrund und „An“ |

## So geht's

1. In das Textfeld klicken, in das geschrieben werden soll.
2. Taste gedrückt halten und sprechen.
3. Loslassen. Windows hört noch kurz weiter (Nachlauf, Standard 0,6 s), damit die letzten Worte nicht verloren gehen, und beendet dann das Diktieren.

Drückst du während des Nachlaufs erneut, diktierst du ohne Unterbrechung weiter.

## Einstellungen

- **Bedienung:** *Gedrückt halten zum Sprechen* (Standard) oder *Drücken startet, nochmal drücken beendet*.
- **Nachlauf nach dem Loslassen:** 0 bis 3 s.
- Die Taste zeigt oben keine Beschriftung mehr, nur das Symbol (beim Zuhören mit „An“). Einen Text kannst du als Anzeigetext in BullDeck setzen.

## Voraussetzungen

- Windows 10/11 mit eingerichtetem Diktieren: Unter Windows 11 heißt es „Spracheingabe“ (Einstellungen → Zeit und Sprache → Spracherkennung), unter Windows 10 „Diktat“. Probier einmal von Hand **Win+H** aus. Funktioniert das, funktioniert auch die Taste.
- Für die Online-Spracherkennung braucht Windows eine Internetverbindung.
- .NET 10 Runtime oder neuer.

## Technik und Grenzen

- Die Taste drückt **Win+H**, also denselben Kurzbefehl, mit dem man das Diktieren von Hand startet. Beim Beenden wird Win+H noch einmal gedrückt. Eine eigene Spracherkennung ist nicht eingebaut, es arbeitet die von Windows mit Satzzeichen, Sprachbefehlen und Sprache aus den Windows-Einstellungen.
- Windows meldet nicht, ob das Diktieren läuft. Das Plugin merkt sich deshalb selbst, ob es das Diktieren eingeschaltet hat. Schließt du das Diktierfenster zwischendurch von Hand, kann die Taste kurz falsch liegen. Einmal drücken bringt sie wieder in Ordnung.
- Zwischen Ein- und Ausschalten liegen mindestens 0,8 s, weil Windows ein zu schnelles zweites Win+H übersieht.
- Ist das Fenster im Vordergrund als Administrator gestartet, blockiert Windows die simulierte Tastenkombination. Die Taste zeigt dann eine Warnung.
- Das Plugin verwendet das übliche Stream-Deck-Plugin-Protokoll (SDK 2) und läuft in BullDeck und in OpenDeck unter Windows.
- Protokoll: `%LOCALAPPDATA%\bullworks-at\Dictation\dictation.log`
- Ausprobieren ohne BullDeck: `Dictation.exe test` startet nach 3 s das Diktieren für 5 s. Klicke vorher in ein Textfeld, z. B. im Editor.

| Datei | Aufgabe |
|---|---|
| `Keyboard.cs` | drückt Win+H (SendInput) |
| `DictationController.cs` | Ein/Aus, Nachlauf, Mindestzeit, was die Taste zeigt |
| `KeyImages.cs` | Tastenbild als SVG |
| `DictationPlugin.cs` | Verbindung zu BullDeck/OpenDeck/Stream Deck |

## Installieren

- **Mit dem BullDeck-Setup:** [BullDeck-Setup.exe](https://github.com/bullworks-at/bulldeck/releases/latest/download/BullDeck-Setup.exe) ausführen und „Dictation“ in der Plugin-Liste anhaken. Ist BullDeck schon installiert, das Setup einfach nochmal ausführen; das bringt auch die Plugins auf den neuesten Stand.
- **Von Hand:** `Dictation-<version>.streamDeckPlugin` unter [Releases](https://github.com/bullworks-at/BullDeck-dictation/releases) herunterladen und ins BullDeck-Fenster ziehen. Bei installierter Stream-Deck-App genügt ein Doppelklick, in OpenDeck *Plugins → Aus Datei installieren*.

## Bauen und testen

```
dotnet publish Dictation.csproj -c Release -o out/com.github.bullworks-at.dictation.sdPlugin
dotnet test tests/Dictation.Tests/Dictation.Tests.csproj
```

- `pack.ps1` baut und verpackt das Plugin als `.streamDeckPlugin`, `test.bat` führt die Tests aus.
- Liegt dieses Repository neben BullDeck (`..\BullDeck-dictation`), baut `build.bat` von BullDeck das Plugin gleich mit.
- Für jedes veröffentlichte Release laufen auf GitHub die Tests, und das Paket wird angehängt.

Die Tests drücken keine echten Tasten. Sie prüfen:
- Halten und Loslassen mit Nachlauf
- Mindestzeit bei kurzem Antippen
- erneutes Drücken im Nachlauf
- Umschalten
- Einstellungen
- Tastenbild

## Datenschutz

Das Plugin **sammelt keine Daten**, enthält keine Statistik oder Telemetrie und **überträgt nichts** – weder an mich (den Entwickler, bullworks-at) noch an irgendeinen anderen Web-Dienst. Es drückt nur Win+H; die Spracherkennung ist die von Windows. Ob Windows dafür Online-Dienste von Microsoft nutzt, stellst du in Windows ein (Datenschutz → Spracherkennung).

## Lizenz

PolyForm Strict 1.0.0 – siehe [LICENSE](LICENSE), © 2026 bullworks-at. Nutzung für nicht-kommerzielle Zwecke erlaubt; Verändern und Weitergeben nicht.
