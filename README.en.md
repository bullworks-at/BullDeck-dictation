# Dictation for BullDeck

*[Deutsche Version](README.md)*

A plugin in the **Stream Deck plugin format** for [BullDeck](https://github.com/bullworks-at/bulldeck) and OpenDeck (Windows). While you hold the key, **Windows dictation** is running and your speech is typed wherever the cursor currently is – Word, mail, browser, Teams and so on.

**Windows only** (10/11).

| Action | What it does | What the key shows |
|---|---|---|
| **Dictate** | hold → Windows listens, release → dictation ends (optional: press to start, press again to stop) | microphone with text lines; red background and „An“ (listening) while active |

## How to use

1. Click into the text field you want to write to.
2. Hold the key and speak.
3. Release. Windows keeps listening for a moment (tail time, default 0.6 s) so the last words are not lost, then dictation stops.

Pressing again during the tail time continues dictation without a break.

## Settings

- **Operation:** *hold to talk* (default) or *press to start, press again to stop*.
- **Tail time after release:** 0 to 3 s.
- The key no longer shows a label at the top, only the icon (plus „An“ while listening). Set a title in BullDeck if you want text.

## Requirements

- Windows 10/11 with dictation set up (Windows 11: “voice typing”, Settings → Time & language → Speech; Windows 10: “dictation”). Try **Win+H** by hand once: if that works, the key works too.
- Windows needs an internet connection for online speech recognition.
- .NET 10 Runtime or later.

## How it works, limitations

- The key presses **Win+H** – the same shortcut you use to start dictation by hand – and presses it again to stop. There is no speech recognition of its own; Windows does the work (punctuation, voice commands and language as set in Windows).
- Windows does not report whether dictation is running, so the plugin keeps track itself. If you close the dictation window by hand in between, the key may be briefly out of step; one press puts it right again.
- At least 0.8 s pass between switching on and off, because Windows ignores a second Win+H that comes too quickly.
- If the foreground window runs as administrator, Windows blocks the simulated key press; the key then shows a warning.
- Uses the standard Stream Deck plugin protocol (SDK 2) and runs in BullDeck and in OpenDeck on Windows.
- Log: `%LOCALAPPDATA%\bullworks-at\Dictation\dictation.log`
- Try it without BullDeck: `Dictation.exe test` starts dictation after 3 s for 5 s (click into a text field first, e.g. Notepad).

| File | Purpose |
|---|---|
| `Keyboard.cs` | presses Win+H (SendInput) |
| `DictationController.cs` | on/off, tail time, minimum time, what the key shows |
| `KeyImages.cs` | key image as SVG |
| `DictationPlugin.cs` | connection to BullDeck/OpenDeck/Stream Deck |

## Install

- **With the BullDeck setup:** run [BullDeck-Setup.exe](https://github.com/bullworks-at/bulldeck/releases/latest/download/BullDeck-Setup.exe) and tick "Dictation" in the plugin list. If BullDeck is already installed, just run the setup again; it also updates the plugins.
- **By hand:** download `Dictation-<version>.streamDeckPlugin` from the [releases](https://github.com/bullworks-at/BullDeck-dictation/releases) and drop it onto the BullDeck window. With the Stream Deck app installed, double-click it; in OpenDeck use *Plugins → Install from file*.

## Build and test

```
dotnet publish Dictation.csproj -c Release -o out/com.github.bullworks-at.dictation.sdPlugin
dotnet test tests/Dictation.Tests/Dictation.Tests.csproj
```

- `pack.ps1` builds and packs the plugin as a `.streamDeckPlugin`, `test.bat` runs the tests.
- If this repository sits next to BullDeck (`..\BullDeck-dictation`), BullDeck's `build.bat` builds the plugin as well.
- For every published release GitHub runs the tests and attaches the package.

The tests press no real keys. They check:
- hold and release with tail time
- minimum time on a short tap
- pressing again during the tail time
- toggle mode
- settings
- key image

## Privacy

The plugin **collects no data**, contains no statistics or telemetry and **transmits nothing** – neither to me (the developer, bullworks-at) nor to any other web service. It only presses Win+H; speech recognition is Windows' own. Whether Windows uses Microsoft online services for it is a Windows setting (Privacy → Speech).

## License

PolyForm Strict 1.0.0 – see [LICENSE](LICENSE), © 2026 bullworks-at. Noncommercial use is permitted; modifying and redistributing are not.
