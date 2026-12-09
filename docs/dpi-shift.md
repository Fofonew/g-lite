# DPI shift plan

The stage a DPI shift button (`90 07`, Sniper on a G502) switches to while held, as G HUB's Assign DPI Shift sets it. Written on 2026-12-09. Kept as read today: a save leaves the byte as it was ([newer-mice.md](newer-mice.md)).

## What's known

- The shift stage is an index into the five stages, like the default stage before it: byte 2 on formats 1 to 5 ([G502.md](G502.md), OMM, omm.py in [research/more-references.md](research/more-references.md)), byte 3 on formats 6 to 8 (lomm-web, OpenGMice, OMM, [newer-mice.md](newer-mice.md)).
- The G600 and G300 keep a DPI instead: G600 byte 12, × 50, 0 off ([G600.md](G600.md)); G300 byte 7, / 250 in the low nibble, 0x40 none ([G300.md](G300.md)). Both stay as read today.
- The G300's byte 7, from PeriHub's `g300.rs` (MIT): the shift is off when 0x40 is set or the low nibble is 0. Turning it off sets 0x40 and keeps the DPI nibble, as Logitech Gaming Software does; turning it on clears 0x40 and writes the nibble; the other bits stay as read. A G300 profile with DPI shift on G9 reads `04` (1000).
- libratbag reads the shift stage (`switched_dpi`) and writes it back as read; it doesn't offer it. lomm (MIT) doesn't edit it either.
- The button action, `90 07`, is in the Bindings list already. The G502 HERO and the original G502 have it on Sniper from the factory ([G502.md](G502.md)).
- 0x8100 fn 0 byte 9, the mechanical layout: G-shift, DPI shift and M keys, each 0 unknown, 1 no, 2 yes ([research/omm/](research/omm/README.md)). Bits 0–1 are G-shift and bits 2–3 DPI shift (libratbag's `hidpp20.c`, MIT: `has_g_shift`, `has_dpi_shift`). Every mouse report that has it reads `0A` (G-shift and DPI shift yes): the G203 LIGHTSYNC, G305 X SUPERLIGHT, G502 (C07D), G502 X, G502 X PLUS, G705 and G903. The G203 and G705 have no sniper button, so it says what the profile format holds, not which buttons the mouse has.
- The reports in [reports/](reports/README.md) hold every profile sector (`0001=…`). The shift byte is never `FF`: it's always a stage index, 0 on every factory profile and most user ones (the G502's factory 1200, 2400, 3200, 6400 with 2400 the default: Sniper drops to 1200). Others set: G502 LIGHTSPEED profile 1 (stage 1, 1000), G604 profile 1 (1), G502 Proteus Spectrum profile 3 (2). On format 7 (the G305 X SUPERLIGHT) byte 3 reads 0.

## Design

**Data.** `State.ShiftStage`, read from byte 2 or 3, and `MouseSettings.ShiftStage`, written by `Build` and `BuildWide`. Presets carry it like the default stage.

**View.** A DPI shift row below the DPI slider in Sensitivity (DPI stage, DPI, DPI shift, then Report rate), a picker of the stages by their DPI. Shown on every mouse that supports it, whatever its buttons do: formats 1 to 8 unless fn 0 byte 9 says no (none does so far). When no button is DPI shift, its hint says to set one in Bindings.

On the G600 and G300, which keep a DPI and not a stage, the row is a slider like DPI's, its lowest position Off: the G600 200 to 8200 in steps of 50 (0 Off), shown but greyed since the G600 is read only; the G300 250 to 2500 in steps of 250 (Off sets 0x40 and keeps the DPI nibble, as PeriHub does), written by Save to mouse with the rest of its report.

**Saving.** The firmware runs the shift, so nothing is sent live: a change waits for Save to mouse, through the same write, backup and CRC. When stages are removed and the shift stage is past the last one, it goes to the last one, as the default stage does.

## Steps

1. Read and show the shift stage, with a self-test check of both offsets against the reports' sectors.
2. Edit and save on formats 1 to 5, golden bytes for `Build`, a trace on a fake G502.
3. Try it on the original G502 (Sniper is DPI shift on its profile 1).
4. Formats 6 to 8, untried, behind the same checks.
5. The G300's slider (save only, a self-test check of byte 7), and the G600's, shown only.

## Open questions

- Whether the mouse needs the reload (0x8100 fn 3) to take a new shift stage. No project found changes it, so only a try will tell; the save already reloads.
