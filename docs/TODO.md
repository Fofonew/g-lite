# To do

The larger pieces have their own plans:

- [G502-plan.md](G502-plan.md): what each G502 still lacks (button names, the G-shift layer, the G502 X PLUS's lighting, format 10, macros).
- [G815-plan.md](G815-plan.md): the G815's onboard profiles, following M1 to M3, G1 to G5 bindings and macros (most of it for the G915 too).
- [readability-plan.md](readability-plan.md): the code's readability.

## G Pro Wireless settings

G HUB has these for the G Pro Wireless (4079, firmware 15.2.26) and G-Lite doesn't yet. Which HID++ feature holds each is still to find: the report's features first ([reports/gprowireless-4079.txt](reports/gprowireless-4079.txt)), then libratbag, Solaar and OMM.

- DPI lighting: Always on (a checkbox).
- Device startup effect: Enable (a checkbox). Done for any device that advertises it in 0x8070 or 0x8071 ([startup-effect.md](startup-effect.md)); the G Pro Wireless's report shows whether it does.
- Low battery mode: Auto (on or off), then Breathing red, Breathing red (primary only), Fixed red or Off.

G HUB's screen also shows Button layout (which side buttons are fitted, four pictures) and "Restore all profile slots to default".

## Other Logitech devices from Solaar's and OpenLogi's dumps

Solaar's `docs/devices` has 131 dumps of real devices; [research/solaar-feature-evidence.md](research/solaar-feature-evidence.md) covers only its G devices. The other 86 (MX Keys, MX Keys Mini, MX Anywhere 3, MX Vertical, LIFT, MX Master 4, the original K380, K780, K850, Pop Keys, ERGO M575, M720, Signature M550, older K and M models) list each feature with its version, each 0x1B04 control with its flags and groups, and each setting's value. They're Solaar's decoded text, not bytes, and GPL: facts only. OpenLogi's `fixtures/devices` has raw bytes (MIT/Apache) for 19 devices, the same seven calls each; not used yet: the MX Keys for Mac, Pop Icon Keys, MX Ergo and MX Master 4.

1. An inventory of the non-G dumps, like the G one: model, ids, features, and what the other devices' screen would show for each. It picks the devices for 2 and 3.
2. Features common there that the screen doesn't have:
   - 0x40A2, F1–F12 swap (9 dumps: the original K380, K780, MX Keys…). G-Lite has 0x40A0 and 0x40A3, not this one, so the K380, which gets the K380s's picture, has no F1–F12 row. The K380's dump shows it working.
   - 0x2205, pointer speed (7 mice whose speed isn't a DPI list).
   - 0x2120, high-resolution scrolling (9), and 0x4520, keyboard layout (8): older versions of features G-Lite has.
   - 0x1B00 and 0x1B03: older 0x1B04s, which G-Lite doesn't read.
3. Demo devices and traces from the dumps for the commonest models (MX Keys, MX Anywhere 3, MX Vertical), like the M650's and K380s's from their reports.
