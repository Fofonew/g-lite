# To do

The larger pieces have their own plans:

- [G502-plan.md](G502-plan.md): what each G502 still lacks (button names, the G-shift layer, the G502 X PLUS's lighting, format 10, macros).
- [G815-plan.md](G815-plan.md): the G815's onboard profiles, following M1 to M3, G1 to G5 bindings and macros (most of it for the G915 too).
- [readability-plan.md](readability-plan.md): the code's readability.

## Devices that would add the most

Ranked on 2026-12-02 by how many people own them, how many models one piece of work covers, and how close the code already is.

1. **Classic HID++ headsets** (G733, G933, G935, G635, G535, G533, the other PRO variants): "Report only" today. The headset screen, sidetone, idle turn-off and battery exist for the PRO X Wireless, and HeadsetControl shows these use the same kind of calls (look the indexes up at runtime, don't copy its fixed ones). The G733 and G935 have lighting too. The PRO X 2 LIGHTSPEED, G522 and A50 use other transports (Centurion, ASTRO's own), a separate and larger job ([research/headsets.md](research/headsets.md)).
2. **Saving on the 0x8101 keyboards** (G915 X, G515 RAPID TKL, PRO X TKL RAPID, PRO X 60, G512 X 75): live only today. The gap is the same on each: writing one profile into a directory that lists several, of other sizes than the G515's ([G915X.md](G915X.md), "Saving: not done"; [G512X.md](G512X.md): byte 2 and why 0x0008 doesn't answer). The G512 X 75 can be tried here.
3. **PRO X SUPERLIGHT 2, DEX, PRO X 2 and the G502 X PLUS**: built, untested. A report from each, and a try. Format 10, which a firmware update gives the G502 X PLUS, is only read ([newer-mice.md](newer-mice.md), [G502-plan.md](G502-plan.md) step 4).
4. **The 0x8080 keyboards** (G512, G513, G810, G910, G PRO keyboard): untested, not saved, no per-key colours of your own. One report checks the family ([keyboards-8070.md](keyboards-8070.md)).
5. **Mice on the general mouse screen that aren't named** (G703, G903, G403, G PRO wired and HERO, G705): probably working through `HidppMouse` (formats 2 and 3). Demo devices and traces from the Solaar dumps of the G703 and G903 HERO, and rows in the README and on the site.

Items 3 and 4 need reports more than code: ask for them in [#11](https://github.com/csmarvz/g-lite/issues/11).

## Mouse screen

- DPI slider: send the DPI only when the slider is released. Sent while dragging, the pointer's speed changes under the hand that moves it.
- DPI: let a value be typed (2111, say), in the steps the mouse takes.
- Macros: record and save them to a button. Today a macro a mouse already holds shows as Macro and is kept, and none can be made. The G502 and G815 plans list it too.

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
