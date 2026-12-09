# G-shift plan

The G-shift layer: a second set of bindings, used while the button or key set to G-shift is held. Written on 2026-12-09. Kept as read today.

## What's known

- Where it is: mouse formats 1 to 5 and the G815 and G915 at 0x60 (16 × 4 bytes), mouse formats 6 to 8 at 0x70 (12 slots, OMM's builders, [research/omm/](research/omm/README.md)), the G600 in bytes 94–153 (kept as read by its save, [G600.md](G600.md)).
- Same encoding as the main buttons at 0x20 (or 0x30), so `Bindings`, `ButtonAction` and `ButtonRows` take it as they are.
- 0x8100 fn 0 byte 9, bits 0–1 = 2: the device has a G-shift layer ([research/more-references.md](research/more-references.md), [research/omm/](research/omm/README.md), libratbag's `hidpp20.c`, MIT: `has_g_shift`).
- lomm (marco-vrinssen/logitech-onboard-memory, MIT) reads the layer and sets one slot of it at a time on formats 6 and up (0x70, `setButton(…, shift: true)`), without copying the buttons first. Every mouse report that has it reads `0A`, the G203 LIGHTSYNC and G705 too, which have no G-shift button: it says what the profile format holds, not which buttons the mouse has.
- G-shift (`90 0B`) is already in `Bindings.MouseActions`, so a button can be set to it today without its layer being seen or changed.
- The reports in [reports/](reports/README.md) hold every profile sector (`0001=…`), so the layer at 0x60 can be read in them:
  - Factory profiles leave it all `FF`, but for those with a G-shift button (the G502's 0103, the G502 X's 0102).
  - A profile G HUB or LGS wrote has it filled with a copy of the buttons, whether a button is G-shift or not: the G903's five, the G Pro Wireless's 2 to 5, the G604's 1 and 2, the PRO X SUPERLIGHT's 1, the G502 X PLUS's 1. Same on the G815 ([G815-G915.md](G815-G915.md)).
  - Real layers: the G502's profile 3 and factory 0103 (G-shift on Sniper, slot 5; key shortcuts on slots 2 to 4, [reports/g502-c07d.txt](reports/g502-c07d.txt)); the G502 X's and X PLUS's 0102 (G-shift on slot 4, [G502X.md](G502X.md)); the G502 LIGHTSPEED's profile 1 (G-shift on slot 4, macros and a media key in the layer, [reports/g502lightspeed-407f.txt](reports/g502lightspeed-407f.txt)); the G815's profile 1, macros ([G815-G915.md](G815-G915.md)).
  - The G-shift button's own slot in the layer: `FF` in the factory profiles and LGS's (the G502's 0003, the G502 X's 0102), `90 0B` in G HUB's (the G502 LIGHTSPEED's profile 1). OMM locks it to G-shift ([research/omm/](research/omm/README.md)).

## Design

**Data.** `State.ShiftButtons`, read next to `Buttons` (`ButtonsOf(profile, 0x60 or 0x70, count)`) on formats 1 to 8, unless fn 0 byte 9 says there's no layer (none does so far). `MouseSettings.ShiftButtons`, written by `Build` and `BuildWide` with one more `CopyButtons`. Presets carry it like `Buttons`; an older preset keeps the layer as read.

**View.** A switch at the top of the Bindings view, `Buttons | G-shift`: `ButtonRows.Show` gets the other array and `Assigned` writes into the layer shown. Not a second set of rows: a G502 already has 11 or more. The button spy lights the same slots in either layer.

**Rules.**
1. A button set to G-shift has its own G-shift slot locked, its row greyed: kept as read (`FF` or `90 0B`, both run on real mice), and `90 0B` when G-Lite sets the button, as G HUB writes it.
2. The switch always shows on a mouse with a layer, whatever its buttons do. While no button is G-shift, a hint says to set one.
3. An unwritten layer (all `FF`) shows as a copy of the buttons and is saved as one, as G HUB and LGS write it: nothing changes until a slot is edited.
4. The layer doesn't need Left click: it only acts while G-shift is held. A hint says so.
5. A macro (`00 <sector>`) shows as Macro and is kept, as in the main layer.

**Saving.** The firmware runs the layer, so nothing is sent live: a change waits for Save to mouse, through the same write, backup and CRC as the buttons. No new protocol code.

**Keyboards.** The G815 and G915: the same layer at 0x60 and the same switch in `KeyboardPage`'s Bindings view, G-shift in their actions only. After the mice, with [G815-plan.md](G815-plan.md).

**G510 and G19.** G-Lite already handles their G keys (`GKeyListener`), so G-shift can be done in software: a G key bound to G-shift switches to a second set while it's held. No onboard memory involved. Only if asked for.

## Steps

1. **Read only.** Read the layer and show it behind the switch, not editable. Check that the reports' layers decode as listed above (the G502's profile 3, the G502 X's 0102, the G502 LIGHTSPEED's profile 1). Self-test check for the offsets.
2. **Edit and save, formats 1 to 5.** Rules 1 to 3, golden bytes for `Build`, a trace on a fake G502.
3. **Try it on the original G502.** Settles what an `FF` slot does (rule 3) and that the firmware runs a layer G-Lite wrote.
4. **Formats 6 to 8,** the 12 slots at 0x70. Untried, behind the same checks.
5. **The G815 and G915,** then the G510 and G19 in software if wanted.

## Open questions

- What an `FF` slot does in the layer for a button other than G-shift: nothing, or the main binding? Rule 3 copies the buttons, so G-Lite never writes one; it matters only for a layer read with some.
- Formats 6 to 8 look the same from one report: the G305 X SUPERLIGHT's (format 7) profile 1 has a copy of the buttons at 0x70, its other profiles and its factory one `FF`. No real layer on these formats has been seen yet.
