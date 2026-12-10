# Webcams: plan

Out of scope for now; left out until more people ask (first asked by @LordWaffles42). Facts and sources in [research/webcams.md](research/webcams.md).

## Why it's separate

The C920 (USB 082D, 0892, 08E5) never shows: G-Lite scans only Logitech's HID collections, and a webcam is USB video and audio, with no HID interface, so it can't be listed or reported. Its settings (brightness, contrast, white balance, exposure, focus, zoom) are standard camera controls Windows reaches through DirectShow (`IAMVideoProcAmp`, `IAMCameraControl`): a scan and a screen of their own, with no code shared with the rest. Windows 11 already has them under Settings, Bluetooth & devices, Cameras. Logitech lists the C920 in Logitech Capture, and the C922's page names G HUB for webcams.

## What G-Lite would add

The C920 forgets every setting when unplugged or after a restart (focus going back to auto is the commonest complaint). People run CamProps or cam-cfg at startup; none of the tools found watches for the camera arriving. G-Lite would keep the values per camera and send them again when it arrives. Then the LED (on, off, blinking, auto) through Logitech's extension unit, once its selector is checked on a real one. Low light compensation (camera control 19, which WebcamFixer turns off) is one of the standard rows.

[marcellarius/CameraControlLib](https://github.com/marcellarius/CameraControlLib) (MIT, C#, made for the C920) is the closest existing code; its DirectShowLib dependency would be replaced by hand-written interface declarations.

## Steps

1. A report from a C920: the device paths of its video interface and the extension units in its descriptors (USB Device Tree Viewer), and which DirectShow controls give a range.
2. A scan of DirectShow's video input devices with `VID_046D`, and a `WebcamPage` with the standard controls (`IAMVideoProcAmp`, `IAMCameraControl`), rows hidden when the camera has no range for them. Open, set, release: never hold the camera. Several cameras with the same name are told apart by device path.
3. Values saved in settings.txt and sent again on arrival and at start.
4. The LED through `IKsControl`, after 1.
