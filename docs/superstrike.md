# PRO X2 SUPERSTRIKE: clicks (HITS)

The SUPERSTRIKE's left and right buttons are analog (inductive) with a motor for the click. G HUB calls their settings HITS: the actuation point, rapid trigger and click haptics, per button. G-Lite shows them in the mouse screen's Clicks section on any mouse with 0x1B0C, and saves them on profile format 8: the PRO X2 SUPERSTRIKE and the PRO X3 SUPERSTRIKE (receiver C54F), on which superstrike-studio was tried. Reported working on a real PRO X2 SUPERSTRIKE (2026-12-10, 0.1.16-beta) by OwnAbbreviations3615, who had asked for the haptics; which settings were tried, and whether a save was, isn't known.

The rest of the mouse (DPI stages, report rate, buttons, saving) is profile format 8, saved like formats 6 and 7 (`docs/newer-mice.md`).

## Identity

Receiver C54D, wireless id 40BD, device index 1 (0xFF on the cable). Report rate up to 8000 Hz (Logitech's specifications). Profile format 8, 255-byte sectors, five profiles, five buttons: 0x8100 fn 0 reads `01 08 01 05 01 05 10 00 FF 0A 04`. No lighting. Its 35 features include 0x2202, 0x8061, 0x8100, 0x1B0C, 0x8090 and 0x80E0.

## 0x1B0C, analog buttons

Its index is looked up at runtime (0x0C on the units seen).

- fn 0: `[flags][button count][top actuation << 2][top rapid trigger << 2][top haptics << 2][..]`, read `00 03 28 14 14 01`: 3 buttons, actuation up to 10, rapid trigger and haptics up to 5. Only buttons 0 (left) and 1 (right) answer.
- fn 2 `<button>`: `[button][actuation][rapid trigger][haptics]`.
- fn 1 `<button> <actuation> <rapid trigger> <haptics>`: sets all three at once and echoes them. Applied right away.

Each value is a level shifted left by 2:

| Byte | Levels | Bits 0 and 1 |
|---|---|---|
| Actuation | 1 to 10 (`04` to `28`), 1 the shortest press | 0 |
| Rapid trigger | 1 to 5 (`04` to `14`), 1 the most sensitive | bit 0: on |
| Haptics | 0 to 5 (`00` to `14`), 0 off | 0 |

A value past the top or with bit 1 set is refused (error 2). G HUB shows haptics as 1 to 6, one more than the level (kazehana99k). G HUB's own write, captured: `11 01 0C 1D 00 0C 09 14`, left, actuation 3, rapid trigger 2 on, haptics 5.

Rapid trigger's bit 0: xatuke's notes set and cleared it on a live X2 and read it back, and superstrike-studio shows it as rapid trigger on or off. mclol0's notes and maxwin keep it as read, calling it a firmware flag. G-Lite shows it as Off, keeping the level, as superstrike-studio does.

## In the profile

Format 8 keeps both buttons at 0x26, 3 bytes each in fn 2's order (left at 0x26, right at 0x29), which the mouse loads at power-on: xatuke read `08 08 0C` twice there and the same values live, and superstrike-studio reads and writes them there on a PRO X3 SUPERSTRIKE. Its factory default is actuation 5, rapid trigger 2 off, haptics 3 (`14 08 0C`).

## What G-Lite does

- Reads fn 0 and both buttons when the screen opens (`MouseProtocol.ReadAnalogButtons`), and shows a Clicks section: Button (Both, Left, Right), Actuation point, Rapid trigger, Click haptics. Both shows a level only when the two buttons have the same one.
- What's saved is read from the running profile's 0x26 (`State.ProfileAnalogButtons`, compared on the bits a save writes, `MouseProtocol.SavedAnalogButtons`): clicks set live and not saved, by G-Lite before a reconnect or by G HUB, show as a change to save.
- A change is sent at once with fn 1, the record's other bits as read. A refused one goes back to what the mouse has, with the error in the status line, so a save can't write it.
- Save to mouse on format 8 writes both records at 0x26 (`MouseProtocol.BuildWide`, `State.SavesAnalogButtons`): the levels and rapid trigger's bit 0, the profile's other low bits kept, as superstrike-studio saves them. After the save's reload (0x8100 fn 3) the saved records are sent with fn 1, as superstrike-studio does (`MouseProtocol.SendProfileAnalogButtons`): whether fn 3 loads them isn't known.
- Each onboard profile keeps its own clicks. The profiles show in the footer (P1 to P5, those off in the directory too); picking one runs it and sends its clicks (read from its 0x26), and Save writes the running one. A profile that's off is turned on when picked, which adds it to the mouse's own profile cycle (`docs/newer-mice.md`).
- Restore the factory profile copies 0x0101, its records with it, and sends them.
- A refusal of those sends after a save, a switch or a restore is ignored: the profile holds the records.
- The report reads fn 0 and fn 2 for both buttons.

Not done: 0x8090 (surface mode) and 0x80E0 (bunny hopping, a scroll filter; xatuke's notes warn its fn 2 writes), angle snapping at 0x22 and the bunny-hop window at 0x25.

## Sources

- [kazehana99k/Logitech-PRO-X2-SUPERSTRIKE-Linux-haptics-actuation-control-](https://github.com/kazehana99k/Logitech-PRO-X2-SUPERSTRIKE-Linux-haptics-actuation-control-) (MIT): 0x1B0C from USB captures of G HUB and a live X2; fn 0, 1 and 2, the levels, the feature table.
- [BuckanovNikita/superstrike-tray](https://github.com/BuckanovNikita/superstrike-tray) (MIT): a Linux tray app on kazehana99k's protocol, per button or linked. No other facts.
- [Adhamura/superstrike-studio](https://github.com/Adhamura/superstrike-studio) (MIT), on a live PRO X3: the profile's records at 0x26, rapid trigger on and off, haptics 0 off, the factory default, the records sent again after a save.
- [mclol0/linux-superstrike](https://github.com/mclol0/linux-superstrike) (MIT), `REVERSE_ENGINEERING.md`: fn 0's layout, applied live.
- [xatuke/logitech-superstrike-pro-x2-controller](https://github.com/xatuke/logitech-superstrike-pro-x2-controller) (GPL-2.0, facts only): format 8's profile map with 0x26, rapid trigger's bit 0 set and cleared live, the live values matching the profile's.
- [pedrolopesuk/maxwin](https://github.com/pedrolopesuk/maxwin) (no licence, facts only): the same record, haptics 0 off.
