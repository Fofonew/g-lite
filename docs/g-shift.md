# G-shift plan

The G-shift layer: a second set of bindings, used while the button or key set to G-shift is held. Written on 2026-12-09. Kept as read today.

## What's known

- Where it is: mouse formats 1 to 5 and the G815 and G915 at 0x60 (16 × 4 bytes), mouse formats 6 to 8 at 0x70 (12 slots, OMM's builders, [research/omm/](research/omm/README.md)), the G600 in bytes 94–153 (read only, [G600.md](G600.md)).
- Same encoding as the main buttons at 0x20 (or 0x30), so `Bindings`, `ButtonAction` and `ButtonRows` take it as they are.
- 0x8100 fn 0 byte 9, bits 0–1 = 2: the device has a G-shift layer ([research/more-references.md](research/more-references.md), [research/omm/](research/omm/README.md)).
- G-shift (`90 0B`) is already in `Bindings.MouseActions`, so a button can be set to it today without its layer being seen or changed. A profile whose layer is all `FF` may leave every button doing nothing while it's held.
- Layers to try against: the original G502's profile 3 (G-shift on the sniper, key shortcuts on the other buttons, [reports/g502-c07d.txt](reports/g502-c07d.txt)); the G502 X's profile 2 ([G502X.md](G502X.md)); the G815's profile 1, whose layer points to macros ([G815-G915.md](G815-G915.md)).
- OMM locks a G-shift button's own G-shift slot to G-shift ([research/omm/](research/omm/README.md)). G HUB fills an unwritten G815 layer (`FF`) with a copy of the buttons ([G815-G915.md](G815-G915.md)).

## Design

**Data.** `State.ShiftButtons`, read next to `Buttons` (`ButtonsOf(profile, 0x60 or 0x70, count)`), only when fn 0 byte 9 says there's a layer. `MouseSettings.ShiftButtons`, written by `Build` and `BuildWide` with one more `CopyButtons`. Presets carry it like `Buttons`; an older preset keeps the layer as read.

**View.** A switch at the top of the Bindings view, `Buttons | G-shift`: `ButtonRows.Show` gets the other array and `Assigned` writes into the layer shown. Not a second set of rows: a G502 already has 11 or more. The button spy lights the same slots in either layer.

**Rules.**
1. A button set to G-shift has its own G-shift slot locked to G-shift, or letting it go wouldn't leave the layer (as OMM does). That row is greyed.
2. While no button is G-shift, the switch is greyed with the hint "Set a button to G-shift first". The layer is saved as read.
3. When the layer is unwritten (`FF`), setting a button to G-shift fills it with a copy of the buttons, as G HUB does on the G815: nothing changes until a slot is edited.
4. The layer doesn't need Left click: it only acts while G-shift is held. A hint says so.
5. A macro (`00 <sector>`) shows as Macro and is kept, as in the main layer.

**Saving.** The firmware runs the layer, so nothing is sent live: a change waits for Save to mouse, through the same write, backup and CRC as the buttons. No new protocol code.

**Keyboards.** The G815 and G915: the same layer at 0x60 and the same switch in `KeyboardPage`'s Bindings view, G-shift in their actions only. After the mice, with [G815-plan.md](G815-plan.md).

**G510 and G19.** G-Lite already handles their G keys (`GKeyListener`), so G-shift can be done in software: a G key bound to G-shift switches to a second set while it's held. No onboard memory involved. Only if asked for.

## Steps

1. **Read only.** Read the layer and show it behind the switch, not editable. Check that the G502 (C07D) profile 3 and the G502 X's profile 2 decode as their docs say. Self-test check for the offsets.
2. **Edit and save, formats 1 to 5.** Rules 1 to 3, golden bytes for `Build`, a trace on a fake G502.
3. **Try it on the original G502.** Settles what an `FF` slot does (rule 3) and that the firmware runs a layer G-Lite wrote.
4. **Formats 6 to 8,** the 12 slots at 0x70. Untried, behind the same checks.
5. **The G815 and G915,** then the G510 and G19 in software if wanted.

## Open questions

- What an `FF` slot does in the layer: nothing, or the main binding? It decides whether rule 3 copies the buttons or leaves `FF`.
- Whether every G502 sets fn 0 byte 9: the reports in [reports/](reports/README.md) can answer it before any code.
- Whether the G-shift button must sit in the same slot in both layers on every format, or only in OMM's builders.
