# To do

The larger pieces have their own plans:

- [G502-plan.md](G502-plan.md): what each G502 still lacks (button names, the G-shift layer, the G502 X PLUS's lighting, format 10, macros).
- [G815-plan.md](G815-plan.md): the G815's onboard profiles, following M1 to M3, G1 to G5 bindings and macros (most of it for the G915 too).
- [readability-plan.md](readability-plan.md): the code's readability.

## Mice in host mode

A 0x8100 mouse in host mode (fn 2 answers `02`) ignores its onboard profiles: G HUB puts it there when its "On-board memory mode" is off. G-Lite then shows no DPI stages, no profile slots and no Save, without saying why (seen on a G Pro Wireless, 2026-11-28; fn 1 `01` brought it back to onboard mode).

- Say so in the status line ("The mouse runs in G HUB's mode, not its onboard profiles"), with a button that switches it back to onboard mode (0x8100 fn 1 `01`), then reloads the screen.

## G Pro Wireless settings

G HUB has these for the G Pro Wireless (4079, firmware 15.2.26) and G-Lite doesn't yet. Which HID++ feature holds each is still to find: the report's features first ([reports/gprowireless-4079.txt](reports/gprowireless-4079.txt)), then libratbag, Solaar and OMM.

- DPI lighting: Always on (a checkbox).
- Device startup effect: Enable (a checkbox).
- Low battery mode: Auto (on or off), then Breathing red, Breathing red (primary only), Fixed red or Off.

G HUB's screen also shows Button layout (which side buttons are fitted, four pictures) and "Restore all profile slots to default".
