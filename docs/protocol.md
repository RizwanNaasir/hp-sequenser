# OMEN Sequencer lighting protocol

Recovered with REA from OMEN Gaming Hub 1101.2609.11.0 (static analysis only; nothing from
the Hub is shipped or called by this project). The Hub's internal name for the keyboard is
`Keyboard_Woodstock`.

## Device

| | |
|---|---|
| USB VID / PID | `03F0` / `1F41` |
| Interface | `mi_02` (HP vendor-defined HID collection) |
| Transport | HID output report written with `WriteFile` |
| Report | 65 bytes: report ID `0x01` + 64-byte packet |

Source: `NonHP_HIDHelper.WriteData` prepends `0x01` to the 64-byte command
(`McuKeyboardLightingSDK.dll`).

## Packet (64 bytes)

| Byte | Field |
|---|---|
| 0 | Command |
| 1 | Index |
| 2 | Length (low) |
| 3 | Length (high, always 0) |
| 4..63 | Data |

## Commands

| Action | Cmd | Index | Len | Data |
|---|---|---|---|---|
| Lighting on | `0x09` | 0 | 1 | `FF` |
| Lighting off | `0x03` | 1 | 22 | all zero |
| Animated effect | `0x03` | effect id | 22 | effect block (below) |
| User mode on (needed before per-key colours) | `0x04` | 0 | 2 | `FC EA` |
| Keys changeable mask | `0x04` | 1 | 18 | 18 bytes, `00` = changeable, `FF` = locked |
| Per-key red | `0x05` | page 0..2 | 60/60/24 | one byte per LED |
| Per-key green | `0x06` | page 0..2 | 60/60/24 | one byte per LED |
| Per-key blue | `0x07` | page 0..2 | 60/60/24 | one byte per LED |

Pages cover LED slots 0-59, 60-119 and 120-143.

The Hub sends "Lighting on" before every effect.

## Effect block (data bytes 4..25)

| Data offset | Field | Values |
|---|---|---|
| 0 | Assigning colours | 0 all keys, 1 selected keys |
| 1 | Show mode | 0 single colour, 1 multi colour, 2 Volcano, 3 Jungle, 4 Ocean, 5 Rainbow |
| 2 | Colour count | 0..3 = 1..4 custom colours, 4 = preset theme |
| 3..5 | Colour 0 RGB | unused by the Hub |
| 6..17 | Colours 1-4 RGB | custom colours, in order |
| 18 | Speed | 0 slow, 1 medium, 2 fast |
| 19 | Size (Ripple) | 0 small, 1 medium, 2 big |
| 20 | Direction (Wave) | 0 inward, 1 outward, 2 right→left, 3 left→right, 4 up, 5 down |
| 21 | Raindrop frequency | the Hub sends the speed value here |

Effect ids (Hub label / SDK name): 1 Color Cycle / Static Shuffle, 2 Starlight / Sparkle,
3 Breathing, 4 Ghosting, 5 Ripple, 6 Wave, 7 Line Streak / X-Shape, 8 Raindrop.

Colour mapping (from `McuKBLightingHSAClient.SetLightingEffect`): with N custom colours,
count = N-1 and show mode = 1 if N > 1 else 0; colours go into slots 1..N. With no custom
colours, count = 4 and show mode = theme id.

## Replies and rejected combinations

Every command gets an input report back on the same interface: bytes 0-1 echo the command and
index, and bytes 4-5 are `EC AC` when accepted or `EC FA` when rejected. Replies arrive 2-8 ms
after the write. A rejected effect leaves the previous effect running.

Measured on the keyboard (2026-11-27): the **Rainbow** theme is rejected for every effect except
Color Cycle and Wave. Volcano, Jungle, Ocean and 1-4 custom colours are accepted by all effects.

Reading state: command `0x80`, index 1; the reply's byte 11 is the current effect id.

## Special keys (P1-P5 and the OMEN key)

These keys don't send normal keystrokes and have no macros stored on the keyboard. Each one sends
**F24** (VK `0x87`, scan `0x76`) and latches an event code in the keyboard:

| Key | Event code |
|---|---|
| P1-P5 | 16-20 |
| OMEN key (Home position) | 32 |

- Read the code: command `0x80`, index 4; the reply's byte 4 is the code.
- Clear it: command `0x01`, index 4, length 1, data `FF` (acknowledged with `EC AC`).

OMEN Gaming Hub's background task (`WoodstockHelper.KeyUpEventHandler`) hooks F24, reads the code,
runs the macro bound to P1-P5, and for code 32 opens itself (`omencommandcenter:`). Verified on the
keyboard 2026-11-27: all six keys send F24 and report the codes above.

## Key layout

144 LED slots. Slot → key mapping and key positions come from the Hub's global layout table
(`KBKeysGlobalData.json`, ordered "by byte order"); some slots are fillers for the same key
or are unused. See `src/SequencerLighting.Core/Layout/SequencerLayout.cs`.
