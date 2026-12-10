# Macros: plan

Make macros, record them and save them to a button or a G key, in the device's onboard memory. Today a macro a device already holds shows as Macro (`Bindings.Describe`, `app/Buttons.cs`) and is kept byte for byte; none can be made or changed. Gathered 2026-12-10. The format facts are in [G815-G915.md](G815-G915.md) ("Macros"), [research/more-references.md](research/more-references.md) ("0x8100 macros") and [G9x.md](G9x.md); this file adds what people want, what other projects did, and the steps.

## How they work on the device

### 0x8100 devices (macro format 1): mice from the G502 HERO on, the G815, G915 and G915 TKL

fn 0 byte 2 is the macro format; every device seen answers 1. A button entry `00 <sector BE16> <offset BE16>` points to the macro (G815: `00 04 00 22`; libratbag reads `00 <sector> 00 <offset>`, the same below 256). From there the device runs steps until `FF`. A step's length comes from its first byte's top three bits: below 0x20 one byte, below 0x40 two, below 0x60 three, below 0x80 five.

| Byte | Step | Checked on |
|---|---|---|
| `00` | nothing for one step | |
| `01` | wait for release: the rest runs when the button is let go | G502 HERO (PeriHub) |
| `02` | start again from the top while held; ends on release, steps after it never run | G502 HERO (PeriHub) |
| `03` | start again forever; pressing again restarts it, other buttons and macros don't stop it, only a profile change does | G502 HERO (PeriHub) |
| `20 <signed>` | wheel notches, positive up | G502 HERO |
| `21 <signed>` | horizontal wheel | not seen |
| `40 <ms BE16>` | delay | G815, G502 HERO |
| `41`/`42 <bits BE16>` | mouse buttons down/up, bit 0 left to bit 4 forward | G502 HERO |
| `43`/`44 <modifiers> <usage>` | key down/up; a modifiers-only press stays held until released | G815, G502 HERO |
| `45`/`46 <usage BE16>` | consumer (media) key down/up | G502 HERO |
| `60 <memory 00> <sector> <offset BE16>` | go on elsewhere, in another sector too | G815, G502 HERO |
| `61 <BE16> <BE16>` | move the pointer (which is X unsure) | not seen |
| `FF` | end | |

PeriHub (MIT, `crates/perihub-core/src/hidpp/macros.rs`, read 2026-12-10) checked these on a real G502 HERO by pressing the buttons and recording what the mouse sent. It also found: two macros can run at once; the mouse's keyboard report takes usages up to 0xA4 and consumer usages up to 0x028C (its report descriptor). libratbag's 3-byte jump is wrong for these devices: the G815 and the G502 HERO both use 5 bytes.

**Where macros live.** Sectors that neither the directory nor a profile uses, 256 bytes (255 on the G Pro Wireless, G502 X, G604), CRC-16 in the last two bytes like a profile; they aren't listed in the directory. G HUB put the G815's at sectors 4, 5 and 12, macros starting at even offsets; omm.py writes them without a CRC, PeriHub and G HUB with one. A sector is free only if no button of any profile (main and G-shift layers) points into it, following jumps. Unused sectors read all `FF`, or all `00` without a CRC.

**What G HUB writes.** On the G815: every key down and up with a 50 ms delay between each two steps, none after the last; text kept as typed, keys overlapping; a second copy of each macro for the G-shift layer, an empty one (`FF`) when it ran out of room. At 12 bytes a character, a long text took nine sectors. A Ctrl+C, a media key or a click alone it saved as plain bindings, not macros.

### HID++ 1.0 mice (G9x, G500, G500s, G700)

A button entry below 0x80 is a macro's address `<page> <offset in words> 00`, in the same 512-byte flash pages as the profiles (pages 2 to 16). Other opcodes (cvuchener/g500 `doc/macro.md`, facts only): `20`/`21` key down/up, `22`/`23` modifiers, `24` wheel, `40`/`41` mouse button, `42` consumer, `43` delay, `44` jump, `45` jump if pressed, `60` move pointer, `61` jump if released with timeout, `80`–`FE` short delays, `01` wait for release, `02` repeat while held, `03` repeat, `FF` end. LGS names its macros in page 4's name area (11 names of 17 characters). Writing goes through `G9xRegisters.Store`, page by page, as profiles do. A second step: the 0x8100 devices are more numerous.

### Others

- 0x8101 keyboards (G515 RAPID, G915 X, PRO X TKL RAPID): nothing known; their directory lists other files, a macro file may be one. A report after G HUB saves a macro to one.
- The G600 and G300 (feature reports): no onboard macros known. The G510 and G19 have no onboard memory: their G keys work only with software, which G-Lite does in [g-shift.md](g-shift.md)'s plan, not here.

## What Logitech's apps offer

- **G HUB** (its [FAQ](https://support.logi.com/hc/en-us/articles/4461144061975-Logitech-G-HUB-FAQs)): four kinds, No Repeat (once per press), Repeat While Holding, Toggle (loops until pressed again) and Sequence (separate On press, While holding, On release). Recorded keystrokes, text, delays and system actions. In onboard memory mode only No Repeat macros of keys and text work: [Logitech](https://support.logi.com/hc/en-us/articles/22102343233943-Some-macros-do-not-work-when-in-Onboard-Memory-mode) lists Repeat While Holding, Toggle, Sequence and text with emoji as not working there. Elsewhere G HUB plays macros itself, which needs it running, at the game's privilege level, and some anti-cheat blocks it ([Logitech](https://support.logi.com/hc/en-us/articles/5299965548055-My-G-HUB-macros-do-not-work-in-some-games)).
- **LGS** ([Logitech](https://support.logi.com/hc/en-us/articles/360023177534)): repeat options None, While pressed and Toggle, and "Record delays between events", all unavailable in onboard memory mode; delays between mouse events added by hand.

So the firmware runs while-held repeats and press/release sequences (`02`, `01`, checked by PeriHub), but neither Logitech app saves them onboard. That's the gap G-Lite can fill without running anything on the PC.

## What people want, and dislike about G HUB

From support articles, forums and Steam threads (no Reddit thread came up in searches; these are anecdotes, not counts):

- **Macros that work without the app running.** The point of onboard memory, and of G-Lite. G HUB's onboard macros are the simplest kind only, so most people keep G HUB running for theirs.
- **Repeat while held and toggle onboard** (auto-click, hold-to-spam). Missing onboard from both Logitech apps. Toggle isn't in the firmware: `03` only stops on a profile change.
- **Holding a key.** "Macros act as if you are just tapping the key when I want to hold it" (Tom's Guide forum): a Sequence (key down, wait for release, key up) does this onboard.
- **Macros saved onboard that disappear or don't save** (Tom's Hardware, Steam, G502 HERO). G HUB gives no feedback; G-Lite reads back after each write.
- **Text and emoji**: G HUB's onboard text breaks with emoji, and stores text as recorded keys with 50 ms between each, so long texts eat the memory. Typing text also depends on the keyboard layout (a Swiss Y was saved as the US Z).
- **The editor**: unclear recording, few explanations (Adobe forum). Delays editable only after recording.
- **Bans and anti-cheat**: software macros (G HUB's engine and Lua scripts) get blocked or flagged in some games; an onboard macro is the device typing, so Windows doesn't mark its input as injected. G-Lite says nothing about whether a game allows macros.

## Open-source projects

| Project | Licence | Macros |
|---|---|---|
| [hex-dump/perihub](https://github.com/hex-dump/perihub) | MIT | Reads and writes 0x8100 macros, checked on a real G502 HERO: Once, Sequence, While held (Forever read only). A packer that places macros in free sectors, continuing with jumps, a macro starting only where its first step and a jump fit; the same macro on two buttons written once; macro sectors written before the profile that points to them, never over sectors in use, so a save stopped halfway leaves every profile pointing to intact macros; restore writes macros first, profiles, then the directory. Also software macros (`softmacro/`). The model to follow; MIT, so its code can be read and reused with credit. |
| [lexr1/omm.py](https://github.com/lexr1/omm.py) | GPL-3.0, facts only | Reads and writes 0x8100 macros on a G502 HERO, sectors without CRC; two macro sectors per profile by default. |
| [libratbag](https://github.com/libratbag/libratbag) | MIT | Parses 00, 40, 43, 44, 60, FF; writes none (Piper has no macro editor for HID++ 2.0). Its jump length is wrong (3, not 5). |
| [ctnkyaumt/Rodent](https://github.com/ctnkyaumt/Rodent) | GPL-2.0, facts only | Stores macros on a G402 (libratbag's format). A repeating macro can't be stopped there (nor in G HUB). |
| [cvuchener/hidpp](https://github.com/cvuchener/hidpp), [cvuchener/g500](https://github.com/cvuchener/g500) | GPL-3.0, facts only | HID++ 1.0 macros: opcodes, a parser, writing on the G500 family. |
| [Sunya0804/logitech_omm](https://github.com/Sunya0804/logitech_omm) | other, facts only | Consumer down/up 45/46; reads the jump as 3 bytes (untested). |
| [A-Bomb/ghubMacroEditor](https://github.com/A-Bomb/ghubMacroEditor) | not checked | Edits G HUB's own database, not the device. |

Software macro engines (Lua scripts for G HUB, GnoHub, the G600 and G13 drivers in [research/github-search.md](research/github-search.md)) need the buttons diverted to the PC, which G-Lite doesn't do.

## G-Lite's design

- **Where:** the Bindings view, mouse and G815/G915. A binding's dropdown gets Macro…, which opens the editor for that button; a macro read from the device opens in it too, and one G-Lite can't read stays Macro, kept.
- **The editor:** a list of steps (key press, key release, a tap = press and release, text, delay, mouse button, media key, wheel) and a kind: Once, Press and release (Sequence: steps on press, steps on release), Repeat while held. Repeat until profile change only with a warning, if at all. No Toggle: the firmware has none.
- **Record:** the keystrokes and clicks typed while the editor has the focus, with or without their delays (a default delay otherwise). Our own window's key events: no diversion, no hook.
- **Text:** typed as taps, each character turned into a usage and modifiers through the current keyboard layout (`VkKeyScanEx`, then scan code to usage), so a Swiss Y stays Y. Characters the layout can't type (emoji) refused with a message, not dropped.
- **Room:** show the bytes free before saving, counted from the sectors free, as PeriHub does; refuse a save that doesn't fit, naming the macro.
- **Saving:** a backup of every sector written; macro sectors first, with their CRC, then the profile, then read back each; never write a sector any profile or macro uses, nor 0x0000 or 0x0100 and up; a changed macro goes to new sectors, the old ones free for the next save. The same macro on two buttons written once. G-shift layer entries keep pointing where they did.
- **Delays:** at least 25–50 ms between down and up by default (G HUB's own advice: games miss faster ones); 0 allowed when edited.

## Steps

1. **Read every macro.** Parse macro format 1 into steps for display (the report already reads the sectors). A fake with the G815's two macros and the G502 HERO's, traces. Cheap, and shows what users have.
2. **Write, on a mouse.** The packer and the save order above, Once and Press and release only, keys and delays. Self-test checks of the bytes against the G815's `asd` (34 bytes) and PeriHub's examples. Tried on the G Pro Wireless here, then a G502 HERO through a reporter.
3. **The editor and Record**, text through the layout, mouse buttons, media keys, wheel.
4. **Repeat while held.** Then Forever, if asked for, with the warning that only a profile change stops it.
5. **The G815 and G915**: same format, G keys and the G-shift layer copy G HUB makes.
6. **HID++ 1.0 mice**, through `G9xRegisters.Store`.
7. **0x8101 keyboards**, after a report shows where they keep macros.

## Open questions

- Whether the G815 and G915 take `01`, `02`, mouse buttons and consumer keys as the G502 HERO does.
- What the G915 TKL's macro entries 2 bytes apart point to.
- Whether a macro sector without a CRC (omm.py) runs on every device; G-Lite writes the CRC anyway.
- `61` pointer move and `21` horizontal wheel: unchecked anywhere.
- Formats 6 to 8 (SUPERLIGHT 2, DEX): their fn 0 macro format and sector count, from reports.
