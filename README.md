# Sequencer Lighting

A small tray app that controls the RGB lighting and the programmable keys (P1-P5, OMEN key) of
the HP OMEN Sequencer keyboard, without OMEN Gaming Hub.

It talks to the keyboard directly over USB (HID, VID `03F0` / PID `1F41`, interface `mi_02`).
No background service and no web view. Settings are saved to
`%APPDATA%\SequencerLighting\profile.json` and re-applied when the keyboard is plugged in or
the PC wakes from sleep.

## Controls

- **Effect**: Color Cycle, Starlight, Breathing, Ghosting, Ripple, Wave, Line Streak, Raindrop
  - colours from a theme (Volcano, Jungle, Ocean, Rainbow) or 1-4 custom colours
  - speed; size (Ripple); direction (Wave)
- **Static**: paint keys by clicking or dragging, fill all keys, and the WASD / FPS / MOBA / MMO /
  P1-P5 presets
- **Off**
- **Keys**: choose what P1-P5 and the OMEN key do: nothing, a shortcut (e.g. `Home`,
  `Ctrl+Shift+Esc`), typed text, or open a program/file/URL. The OMEN key acts as **Home** by
  default. The keyboard sends F24 for these keys; the app reads which key it was and performs the
  action, so this works while the app is running in the tray.
- Tray menu: open panel, lighting on/off, re-apply, exit. Optional start with Windows.

## Download

Grab `SequencerLighting.exe` from the
[latest release](https://github.com/RizwanNaasir/hp-sequenser/releases/latest) and run it. It's a
single self-contained file for 64-bit Windows 10/11; nothing else needs installing. It starts in
the tray; tick "Start with Windows" in the panel to keep it running. Quit OMEN Gaming Hub (or
uninstall it) so the two don't fight over the keyboard.

## Install from source

```powershell
.\scripts\install.ps1
```

Builds a release copy into `%LOCALAPPDATA%\Programs\SequencerLighting`, sets it to start with
Windows, and starts it in the tray. Run it again to update; add `-NoAutoStart` to skip starting
with Windows. Startup, exits and crashes are logged to `%APPDATA%\SequencerLighting\app.log`.

## Build and run

Requires the .NET 10 SDK.

```powershell
dotnet test
dotnet run --project src/SequencerLighting.App
```

`--tray` starts it hidden in the tray (used by "Start with Windows").

If OMEN Gaming Hub is running, it may write its own lighting over these settings. Quit it, or
stop it starting with Windows.

## How the protocol was found

See [docs/protocol.md](docs/protocol.md).
