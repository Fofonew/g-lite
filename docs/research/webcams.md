# Webcams (C920 and kin)

Gathered 2026-12-10 for the TODO's Webcams section. Nothing here is tried on a real camera.

## Ids

From [usb-id-registry.md](usb-id-registry.md): 082D HD Pro Webcam C920 (the original, with onboard H.264), 0892 C920 HD Pro Webcam, 08E5 C920 PRO HD Webcam, 085C C922 Pro Stream. Names only; a C920s or C920e may have other PIDs.

## Transport

- USB Video Class (UVC) plus USB Audio for its microphones. No HID interface and no HID++, so `Devices.cs`'s scan never sees it.
- Standard controls (brightness, contrast, saturation, sharpness, gain, white balance and its auto, backlight compensation, power-line frequency, exposure and its auto, focus and its auto, zoom, pan, tilt) go through DirectShow on Windows: `IAMVideoProcAmp` and `IAMCameraControl` on the capture filter found with `ICreateDevEnum` (`CLSID_VideoInputDeviceCategory`). COM interop from .NET 4.8 works without a package, declared by hand.
- Vendor controls are UVC extension units (XU). Windows reaches them through `IKsControl` with a `KSP_NODE` whose property set is the XU's GUID from the descriptor; property id 0 reads the unit's info, controls count from 1 ([Microsoft: extension unit plug-in architecture](https://learn.microsoft.com/en-us/windows-hardware/drivers/stream/extension-unit-plug-in-architecture)).
- Logitech's XUs, as libwebcam/guvcview's `logitech.xml` and community wikis give them (unconfirmed on a C920 here):
  - `{82066163-7050-AB49-B8CC-B3855E8D221F}`, user hardware control: LED1 mode (bits 0–7: 0 off, 1 on, 2 blinking, 3 auto) and frequency (bits 16–23) ([TechInfoDepot](https://techinfodepot.shoutwiki.com/wiki/82066163-7050-ab49-b8cc-b3855e8d221f)). A 2015 Ubuntu thread reports the LED entries showed in guvcview but didn't change the LED on a C920.
  - The same GUID is also written `{63610682-5070-49AB-B8CC-B3855E8D221F}`, its first three fields byte-swapped (as it sits in the USB descriptor); check which order the API wants.
  - `{82066163-7050-AB49-B8CC-B3855E8D221D}` and `{63610682-5070-49AB-B8CC-B3855E8D221D}` appear in the Linux uvcvideo quirk list (Logitech modules with a 20-control XU); what the controls do isn't documented there.
  - The selector numbers need checking against the camera's own descriptors (USB Device Tree Viewer, or `lsusb -v` on Linux) before anything is written.

## Settings don't stick

The C920 keeps none of its UVC settings: they reset when it's unplugged, the PC restarts, or an app opens it with its own (OBS forum threads, [1](https://obsproject.com/forum/threads/why-does-my-webcam-settings-in-obs-keep-resetting-configure-video-setting.107243), [2](https://obsproject.com/forum/threads/solution-for-logitech-c920-loosing-configuration-settings-camprops-by-roland-weigelt.152566)). Users work around it with CamProps or cam-cfg run at startup, which apply saved values again. Focus drifting back to auto is the commonest complaint. That's the one thing a tray app could add over Windows' own Cameras page: keep the values and send them again when the camera arrives (a device-arrival notification for the video interface class, `KSCATEGORY_VIDEO_CAMERA`).

## Projects that do it already

Checked 2026-12-10 with `gh repo view`.

| Repo | Licence | Last push | What it does |
|---|---|---|---|
| [marcellarius/CameraControlLib](https://github.com/marcellarius/CameraControlLib) | MIT | 2021-05 | C# library and WinForms app made for the C920: focus, zoom, exposure and the other `IAMCameraControl`/`IAMVideoProcAmp` properties, with presets. Over DirectShowLib (a DLL G-Lite wouldn't take: its interface declarations would be written by hand). The closest to what G-Lite would do. |
| [Oliphan/WebcamFixer](https://github.com/Oliphan/WebcamFixer) | MIT | 2020-06 | One call, run at startup: camera control property 19 (`KSPROPERTY_CAMERACONTROL_AUTO_EXPOSURE_PRIORITY`, "low light compensation", which halves the frame rate in dim light on a C920 and C922) set to 0 on every video input, through AForge. |
| [allanhanan/duvc-ctl](https://github.com/allanhanan/duvc-ctl) | MIT | 2026-07 | C++, Python and CLI over DirectShow: every standard property, and `vendor/logitech.h` with a Logitech property set `{82066163-7BD0-43EF-8A6F-5B8905C9A64C}` and ids 1–10 (RightLight, RightSound, face tracking, LED 4…). Neither the GUID nor the ids cite a source, and they don't match the XU GUID above: don't trust them without a try. |
| [joelpurra/uvcc](https://github.com/joelpurra/uvcc) | GPL-3.0 | 2026-08 | Node CLI over libusb (UVC requests sent directly), lists the C920 (`1133:2093`) as tried. Facts only. On Windows it needs a libusb driver in place of the camera's, so not G-Lite's route. |
| [babldev/camera-cli](https://github.com/babldev/camera-cli) | MIT | 2022-07 | macOS, libuvc; broken since Monterey. |

Not on GitHub: CamProps by Roland Weigelt (free, closed source, [blog](https://weblogs.asp.net/rweigelt/adjust-save-and-restore-webcam-properties-with-camprops)) saves and restores the properties the driver's dialog shows, per camera, from a command line at startup; CamooZ (commercial) does the same and was reported to mix up three C920s plugged in at once, a case to handle (several cameras with the same name: tell them apart by device path).

None of them watches for the camera arriving: they're run at startup or by hand. Nothing found that sets the C920's LED on Windows.

## Logitech's own software

Logitech Capture lists the C920, C920s, C922 and StreamCam ([Capture](https://www.logitech.com/en-us/product/capture), Windows 10); the [C922's page](https://logitech.com/en-us/products/webcams/c922-pro-stream-webcam.html) names G HUB for webcams; Logi Tune covers newer models (which ones, unchecked). One OBS user says Logi Tune doesn't keep the settings either, and another that G HUB's management of the camera had to be turned off.

## What a webcam screen would take

- A separate scan (DirectShow's video input devices, filtered on `VID_046D` in the device path) and a `WebcamPage` with the standard controls, each row hidden when `GetRange` fails.
- Saved values per camera in settings.txt, sent again on arrival and when G-Lite starts.
- Optional: the LED through the XU, once the selector is confirmed on a real one.
- Cost: COM interop for DirectShow and `IKsControl` (a few hundred lines), no code shared with HID++. The camera must not be held open: DirectShow's property interfaces work on a filter that isn't streaming, but some apps may refuse the camera while G-Lite has the filter, so open, set and release.
