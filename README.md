# Sequencer Lighting

A small tray app that controls the RGB lighting of the HP OMEN Sequencer keyboard, without
OMEN Gaming Hub.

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
- Tray menu: open panel, lighting on/off, re-apply, exit. Optional start with Windows.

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
