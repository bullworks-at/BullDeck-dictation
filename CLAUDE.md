# Dictation (BullDeck-Plugin)

Windows-Diktieren per Taste. Kennung `com.github.bullworks-at.dictation`, Aktion `…dictation.dictate`. Allgemeine Regeln: siehe `..\..\CLAUDE.md`.

## Funktion

- **Diktieren:** gedrückt halten → Win+H (Windows-Spracheingabe), loslassen → nach Nachlauf (Standard 600 ms, 0–3000) nochmal Win+H. Alternativ Modus „Umschalten“.
- Windows meldet den Zustand nicht: der Controller merkt sich ihn selbst. Mindestens 0,8 s zwischen Ein und Aus (`DictationController.MinOpen`). Erneutes Drücken im Nachlauf bricht das Beenden ab.
- Anzeige: zuhören = **roter Hintergrund** und „An“ (wie Mikrofon an in Sound Control); sonst kein Hintergrund.
- Muss auch in **OpenDeck (Windows)** laufen: nur SDK-2-Standardereignisse, Ersatzwerte, wenn etwas fehlt.

## Aufbau

- `src/Keyboard.cs` – Win+H per SendInput (`IKeyboard`, für Tests austauschbar).
- `src/DictationController.cs` – Logik, Einstellungen (`DictationSettings`), `KeyView`; `src/KeyImages.cs` – SVG; `src/DictationPlugin.cs` – Protokoll.
- Tests: `tests/Dictation.Tests` (`test.bat`), mit `FakeKeyboard` und steuerbarer Uhr.
- Ausprobieren: `Dictation.exe test`. Protokoll: `%LOCALAPPDATA%\bullworks-at\Dictation\dictation.log`.
- Manifest-Bilder (`sdPlugin/imgs`) wurden aus dem SVG-Symbol in `KeyImages.Icon` erzeugt.
- Hochladen und Release: `push.bat` eine Ebene höher in `BullDeck-Projekte` (für alle Repos gemeinsam; Beschreibung in `BullDeck\CLAUDE.md`). Im Repo selbst gibt es keine `push.bat`.
