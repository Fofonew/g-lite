# Devices to enable

Devices, or parts of them, that G-Lite shows but doesn't change or save yet, and what each is waiting for. Written on 2026-12-09.

- **G700 and G700s:** DPI and report rate are live only, never saved, because cvuchener's g500 docs mark two flash steps (0xA0 and 0xA1) as unknown for them. But an LGS capture of a G700s save matches the G9x save sequence G-Lite already uses byte for byte ([G9x.md](G9x.md), [research/more-references.md](research/more-references.md#g9x-saving-hid-10-flash-write)), and their profile layout is documented (g500 `doc/profile/g700s.md`, hidpp's `ProfileFormatG700`). The closest to being enabled.
- **G9:** DPI, rate and colour (0x57, since 2026-12-10) are live; nothing is saved. Its 56-byte profile is documented (g500 `doc/profile/g9.md`, libratbag's `_hidpp10_profile_9`, hidpp's `ProfileFormatG9`), and saving would use the same G9x sequence. Both writers that exist are wrong for it (libratbag puts 13 buttons into the G9's 10, hidpp puts the modes over the colour), so G-Lite would need its own, and nobody has confirmed a G9 save ([G9x.md](G9x.md)). Needs a report from one: its pages, and whether 200 DPI is `0x81` (G-Lite, cvuchener) or `0x80` (libratbag since 2017).
- **Profile formats 9 and 10:** the G502 X family after a firmware update. Only read, with no stages or buttons shown, because format 10's layout is only partly known ([newer-mice.md](newer-mice.md), [G502-plan.md](G502-plan.md) step 4). Needs a report from one.
- **G560:** its audio visualizer effect (0x07) isn't offered, because no source gives its parameters ([G560.md](G560.md)).
- **G5:** nothing to enable: it has no profiles to save ([G9x.md](G9x.md)).
