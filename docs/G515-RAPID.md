# G515 RAPID TKL

A wired, low-profile TKL with analog switches (USB C363). G-Lite gives it live lighting through `KeyboardKinds.For`, with the G515 TKL's picture without its top strip, its profiles in the footer, and Save, which writes the lighting into the profile it runs (`KeyboardKinds.SavesRunningProfile`). Untested: the first report ([reports/g515rapidtkl-c363.txt](reports/g515rapidtkl-c363.txt), firmware U1 78.00, build 0004, 2026-12-04) doesn't say whether the lighting worked.

## The keyboard

From Logitech's setup guide (`g515-rapid-tkl-setup-guide-emea.pdf`) and a product photo:

- The G515's main block. Above it, a round Game mode button with a small light beside it on the left, and a Caps Lock light on the right. No media keys, no roller, no brightness key.
- Three onboard profiles, picked with FN+F2, F3 and F4, each with its own LED colour, actuation point and Rapid Trigger (1.0 mm on, 1.0 mm off, 1.5 mm on). FN+F5 picks a fourth, the Customizable Analog Profile, whose actuation point (FN+F6) and Rapid Trigger (F7 in that mode) are set on the keyboard; the number keys light up to show the value.
- On the FN layer: play, stop, previous, next, mute, volume and brightness (5 levels).
- Game mode blocks the Windows and Menu keys.

## What the report shows

- The G515 TKL's features without the wireless ones (0x1004 battery, 0x1D4B, 0x0007), plus 0x00C3, 0x1B08 and hidden 0x18A1, 0x920B and 0xF008. 0x4540 gives layout 0x0F, which G-Lite takes as ISO.
- 0x8081 lists the G515's ids (0x00–0x4F, 0x61–0x6F, 0xFE) and five more: 0x96, 0x98, 0x99, 0x9A, 0x9B. On the G915 family Brightness, Play, Mute, Next and Previous are 0x99 and 0x9B–0x9E; OpenRGB has the PRO X RAPID's Brightness, Play and Next at 0x96, 0x98 and 0x9A, so these five are the same keys three ids down. This keyboard has none of them: they are probably the PRO X TKL RAPID's, from a shared firmware, or its two lights. A try would tell which, if any, lights.
- 0x8101 directory 0x0000: CRC32 `145A457F`, 5 entries (the G515's has 1, the G512 X 75's 6). The first is `01 8101 40 6D`, CRC32 `506DC513`, file 08: a profile of 0x6D (109) bytes, as on the PRO X TKL RAPID. This report read only 16 bytes of a directory, so the other four aren't shown (reports after 0.1.7-beta read it whole); from the guide and rigdeck's PRO X TKL RAPID capture (08, 09, 0A and the Rapid Trigger file 0B), they would be the other profiles and the analog settings.
- The factory directory 0x0100 has 4 entries, the first file 01 (0x6D bytes, CRC32 `3BD406DE`).
- 0x0008 answers (the G512 X 75's didn't) and differs from the factory profile, so software wrote it (G HUB, probably). Bytes 0–1 `00 01` (the factory's `01 01`), 2–5 `FF`, the name from byte 6 in UTF-16 big endian ("PROFILE_NAM", 12 characters at most), and a static colour record at 0x29 (`01 0B C7 FD 02`) where the factory has `01 FF 72 03` at 0x1E and 0x29 and `01 80 39 01` at 0x34 and 0x3F. Its CRC32 (the G515's, `G515Profile.Crc32`) is `506DC513`, the one its entry lists; the factory profile's isn't (`66B658C7` for `3BD406DE`), as on the other 0x8101 keyboards. From 0x1E the layout is the G515's: four 11-byte records, the lighting twice, then the dimmed copies at half the colour (`FF 72 03`, then `80 39 01`), and the record choice at 0x4A (0, the second of each pair, which G HUB wrote here). The header differs (bytes 0–5, no idle times on this wired keyboard, and the name), and so do the 10 bytes past the G515's 99: 0x5C reads `0A` in the factory profile (1.0 mm, its actuation point per the guide) and `14` in the user one, so they look like the analog settings, which a save must keep as read.

## Profiles

G-Lite shows the profiles its directory lists as P1, P2… in the footer (in the directory's order, so P1 should be FN+F2's). The calls are the G915 X's (docs/G915X.md), untried on this keyboard:

- The running profile: 0x8101 fn 6 `00` answers `<mode> 00 <entry>`, read when the screen loads, when the keyboard sends an 0x8101 event, and when the window is activated (for a switch made while it was in the tray).
- Picking one: 0x8071 fn 5 `01 00 00` (the lighting back to the keyboard), fn 6 `0B`, fn 9 `81 01 01 00 <entry> 00 6D <CRC32>` with the CRC the entry lists, then fn 6 `00` must name the entry. G-Lite's lighting, when there is one, is set again over it (0x8071 fn 5 and fn 8, without host mode: below).
- To find out on a real one: whether FN+F2 to F4 send the event, and whether the state names the entry while G-Lite holds the lighting.

## Taking the lighting

[wentyss/signalrgb-logitech-g515-rapid-tkl](https://github.com/wentyss/signalrgb-logitech-g515-rapid-tkl) (MIT), a SignalRGB plugin tested on a G515 RAPID TKL (C363, interface 2), sends the start-up G HUB sent, captured. With this keyboard's feature indexes (0x06 is 0x8071, 0x07 0x8081, 0x0D 0x1B05):

- 0x8071 fn 8 `00 00 00`, fn 7 `00…`, fn 3 `00 00 20`, fn 5 `00 00 00` (the power mode, power settings, an NV setting and the control, read), then fn 5 `01 03 07`, fn 8 `01 01 00` (full power), fn 5 `01 03 05`; then fn 1 `00 01 00 00 00 02 …` (cluster 0 Static) and 0x1B05 fn 1 `00 00 00`.
- No 0x8101 call: G HUB doesn't put it in host mode. G-Lite takes it without host mode too, with its own control call (0x8071 fn 5 `01 03 04`, as on every keyboard, where G HUB sends `01 03 07` then `01 03 05`) and fn 8 `01 01 00` (`G915Lighting.Claim`), where it sends 0x8101 fn 6 `05` first on the other 0x8101 keyboards (`KeyboardPage.HostMode`), so the profile's actuation point and Rapid Trigger should stay in force. G-Lite 0.1.7-beta did put it in host mode and never back: unplugging it once, or picking a profile in the footer (fn 6 `0B`), ends that.
- Per-key colours as on the G515: 0x8081 fn 1 (four `id R G B`), fn 5 (three ranges), fn 3 (5-bit deltas from an id) and fn 7 to show the frame. Its 87 ids are the G515's (0x01–0x6F); it lights none of 0x96–0x9B. It answers 0x08, busy, to commits sent too fast; the plugin sends a frame at most every 50 ms.
- Its README: the keyboard can show its onboard lighting briefly before the plugin takes it, and Windows Dynamic Lighting turned on from G HUB froze the lighting after a while.

## Saving

Save (Save to P1 when the footer shows the profiles) writes into the profile the keyboard runs (`G515Profile.ReadRunning`, `BuildRapid`, `StoreRunning`; tried on a fake built from the report's bytes, not on a real one):

1. The state names the entry that runs; a keyboard that switched since the footer last showed it is refused, and so is one whose state names none while its directory lists several profiles.
2. The directory is read whole: its entries (5 + 10 bytes an entry) first, then with the FF that ends the G515's when the CRC32 doesn't check without it; one that doesn't check either way is refused, so a directory read short is never written back.
3. The entry must be a profile of 0x6D bytes in user storage, its file listed by no other entry, and the profile's CRC32 the entry's.
4. A backup of the directory and the profile (Backups restores one into the same profile).
5. The profile with only its light records and the record choice changed (`G515Profile.BuildProfile`, the G515's, keeping bytes 0–29 and from 0x4B as read), written to its file; then the directory with that entry's CRC32 and its own; then fn 9 runs it, and the keyboard shows the saved lighting.

The other files (the other profiles, the analog settings) are never written, nor anything from 0x0100. mevdschee/logirgb (MIT) changes only the active profile's entry the same way on a G515 Rapid TKL ([G915X.md](G915X.md)). No factory restore: the factory files don't carry a plain CRC32.

A save that stops between the profile and the directory (the cable pulled) leaves a profile that doesn't match its entry: Save then refuses and says to restore the last backup, and Backups writes it back, accepted because its CRC32 is the one the directory still lists (`ReadRunning`'s `repairWith`).

Only the G515 RAPID TKL saves (a name with G515 and RAPID, and 0x8101): the PRO X TKL RAPID's profiles have the same length, but no report shows their layout. Its key picture isn't marked as a guess, since the plugin above maps its 87 keys to the G515's ids.

Its reporter confirmed on 0.1.8-beta that it works and that a save stays in the keyboard's memory (#27, 2026-12-05). A report from 0.1.8-beta would still show the whole directory and the other files.
