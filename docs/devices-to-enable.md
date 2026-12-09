# Devices to enable

Devices, or parts of them, that G-Lite shows but doesn't change or save yet, and what each is waiting for. Written on 2026-12-09.

- **G700 and G700s:** DPI and report rate are live only, never saved, because cvuchener's g500 docs mark two flash steps (0xA0 and 0xA1) as unknown for them. But an LGS capture of a G700s save matches the G9x save sequence G-Lite already uses byte for byte ([G9x.md](G9x.md), [research/more-references.md](research/more-references.md#g9x-saving-hid-10-flash-write)), and their profile layout is documented (g500 `doc/profile/g700s.md`, hidpp's `ProfileFormatG700`). The closest to being enabled.
- **G9:** its profile layout is documented (g500 `doc/profile/g9.md`, libratbag's `_hidpp10_profile_9`), and saving would use the same G9x sequence. Held back because libratbag's writer puts 13 buttons into the G9's 10 ([G9x.md](G9x.md)); G-Lite would need its own writer for it.
- **Profile formats 9 and 10:** the G502 X family after a firmware update. Only read, with no stages or buttons shown, because format 10's layout is only partly known ([newer-mice.md](newer-mice.md), [G502-plan.md](G502-plan.md) step 4). Needs a report from one.
- **G560:** its audio visualizer effect (0x07) isn't offered, because no source gives its parameters ([G560.md](G560.md)).
- **G5:** nothing to enable: it has no profiles to save ([G9x.md](G9x.md)).
