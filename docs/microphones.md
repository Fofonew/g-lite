# Microphones

The Logitech G microphones that speak HID++ 2.0 over their own USB cable, at index 0xFF. G-Lite gives them `MicPage` (`app/MicPage.cs`) and `MicProtocol` (`app/Microphone.cs`). Experimental: built from a report and other projects' notes, not tried on a microphone yet.

The older Blue microphones (Yeti, Yeti Nano, Yeti X) don't use HID++ and aren't covered.

## Yeti Orb

From @LordWaffles42's report (#36, [reports/yetiorb-0ad5-20261205-1420.txt](reports/yetiorb-0ad5-20261205-1420.txt)):

- USB 046D:0AD5, firmware CMI 02.65. 0x0005 names it by its part number, 888-000535, so the scan takes its USB product name instead (`Devices`).
- Features: 0x0001, 0x0003, 0x0005, 0x8071 v3, 0x0011, 0x1807. No 0x8040 and no 0x8370: nothing but the light can be set over HID++.
- 0x8071 fn 0 `FF FF 00` answers `FF FF 04`: byte 2 counts 4 clusters. Fn 0 answers for clusters 4 to 7 too, repeating cluster 3, so G-Lite reads only as many as byte 2 says (`MicProtocol.Clusters`, and the report).
- The clusters' locations are 0x0081, 0x0082, 0x0084 and 0x0083. Where each one is on the microphone isn't known, so the meter lights them in the order of their indexes, and the picture draws them as a ring in that order.
- Each cluster lists four effects: 0x00 Off, 0x01 Static, 0x0A Breathe (default period 1000 ms) and 0x03 Cycle (8000 ms). Byte 6 of each cluster's info is 1: the clusters may store an effect (flags 0x03), which the G815's can't. Not tried.
- 0x8071 fn 5 `00 00 00`, fn 7 and fn 8 had no answer in the report.
- Logitech's product page: mute always shows red and can't be changed; G HUB sets the light's power-on and active states.

## Yeti GX

From [hicham-bouchikhi/yeti-gx-linux](https://github.com/hicham-bouchikhi/yeti-gx-linux) (MIT, from G HUB captures, checked on a real GX, USB 046D:0AFC, firmware 2.00). HeadsetControl lists 0AFC among the PRO X 2's ids too, so G-Lite tells the GX by 0x8370, not its id, and a device with sidetone (0x8300) keeps the headset screen.

- Features: 0x0001, 0x0003, 0x0005, 0x0011, 0x00C2, 0x1602, 0x180A, 0x1E81, 0x4610, 0x8040, 0x8071, 0x8081, 0x8370.
- 0x8370, microphone settings: fn 2 `00 <field>` reads a field, answering `00 <field> <type> <value>`; fn 3 `00 <field> <value>` writes one. Field 0 is mute (0 muted, 1 not), 1 the gain (0 to 100), 2 Smart Audio Lock read (0 off, 1 on), 5 Smart Audio Lock written (06 off, 07 on). Fields 3 and 4 answer an error.
- The mute button sends fn 2 with software id 0, the field at byte 5 and its value at byte 6 (`MicPage.Heard`, from `MainWindow.Heard`). A write sends no event, so G-Lite reads the fields again after one.
- Blue VO!CE runs in G HUB's audio driver: G HUB only sets the gain and Smart Audio Lock for it.
- Its clusters aren't known; the fake uses the Orb's.

## Lighting

- The microphone's own effects go to every cluster that lists them: 0x8071 fn 1 `<cluster> <effect index> <10 parameters> 01` (flags 01: shown now, not stored). Static is the colour; Breathe the colour, the period big endian at 3 and the intensity at 6; Cycle the period at 5 and the intensity at 7. As [orhunakkan/lumen](https://github.com/orhunakkan/lumen) (MIT) sends them to a Yeti Orb.
- A microphone that answers fn 1 with error 5 gets software control first, fn 5 `01 03 04`, then fn 1 again (lumen does this on error 5; the keyboards need it). It isn't given back.
- G-Lite keeps the light as `lighting.<device>` and sets it again when the screen loads, at a scan too (`SendsAgain`).

## Voice effects

G-Lite draws them from the microphone's own sound, marked Stream in the Effect list:

- **Voice brightness**: the colour, as bright as the voice is loud.
- **Voice color**: the quiet colour turning into the loud one.
- **Voice meter**: the clusters lit one after the other, from the quiet colour to the loud one (two clusters or more).

The microphone is opened through waveIn by its name in Windows (`MicrophoneCapture.Find`, 48 kHz mono, four 50 ms buffers); when Windows doesn't list it by name, the default microphone, and the Sensitivity row says so. Every 50 ms, the loudest buffer's RMS in dB maps to a level through a 30 dB window (-45 to -15 dB at sensitivity 50, 20 dB lower at 100); the level rises at once and falls at 2.5 a second, and a frame goes out only when it moves a 2% step, all of it every 2 s, as Static on the clusters whose colour changed (`MicProtocol.Frame`, checked in SelfTest). Windows shows the microphone in use while one runs. A frame that times out drops the connection; the next ticks read the microphone again, at most every 3 s, and the effect goes on.

## To try on a real one

- Whether the Orb needs software control for fn 1, and whether fn 5 works on it (it didn't answer fn 5 `00 00 00`).
- Which cluster is where, and whether the meter's order looks right.
- Whether flags 0x03 stores an effect (byte 6), for a Save to microphone.
- The GX's clusters and its 0x8040 and 0x8081.
