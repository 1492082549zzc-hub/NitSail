<img src="assets/NitSail.png" alt="" width="76">

# NitSail

**Windows brightness and ambient light controls for use with Apple Studio Display.**

Independent software. Apple Inc. does not sponsor, authorize or endorse this project.

[简体中文](README.zh-CN.md) · [Download for Windows x64](https://github.com/1492082549zzc-hub/NitSail/releases/latest) · [Report an issue](https://github.com/1492082549zzc-hub/NitSail/issues)

<p align="center"><img src="docs/en.png" width="370" alt="NitSail control panel with a brightness slider, ambient light and three presets"></p>

NitSail changes the display's backlight over USB HID. A single portable Windows app provides manual control, smooth automatic brightness, three editable brightness presets and a compact tray panel. It works offline. No Boot Camp, administrator access, command-line helper or separate runtime installer is needed on a standard Windows 11 x64 installation.

## Get started

1. Connect **one** Studio Display with a USB data path to the PC. The picture can work even if the USB controls are missing.
2. Extract the release ZIP to a permanent folder and run `NitSail.exe`. The build is unsigned. Review the source or compare the ZIP with the release SHA-256.
3. Click the sail in the notification area to toggle the panel. The × button hides the panel and the arrows switch compact view. To quit, right-click the sail and select **Quit NitSail**. Use the gear to edit limits, presets, language and launch at login.
4. Turn on **Automatic brightness** if desired. It starts off. Moving the slider, using a brightness hotkey or choosing a preset returns to manual mode.

| Shortcut | Action |
|---|---|
| Ctrl + Alt + K | Toggle the panel |
| Ctrl + Alt + Page Up / Page Down | Raise / lower brightness by 5 points |

A shortcut can be unavailable if another app has registered it. The panel still works. Use the tray menu to reconnect or quit. Avoid running two automatic brightness controllers together.

## Keep the sail visible

Enable **Open at login** to start directly in the tray. In Windows 11, open **Settings → Personalization → Taskbar → Other system tray icons** and turn on **NitSail.exe**. Windows stores the visibility setting per executable path. Keep the app in the same folder when upgrading.

When upgrading from v0.1, turn off the previous app's login option and quit it first. Preferences and login entries are independent in this version.

## Compatibility and limits

- Tested on Windows 11 x64 with a Studio Display exposing Apple USB product ID `1118`. The code also allows `1114`, which still needs hardware testing. Requires .NET Framework 4.8. Other displays, XDR and simultaneous control of multiple displays are outside this release.
- Automatic mode selects only the Studio Display's ambient light sensor. If a reading is unavailable, the app holds brightness. A two-second sample interval, exponential smoothing and a three-point dead band reduce flicker. The target advances in one-point steps. Change the limits to taste.
- The percentages are relative brightness controls. The presets do not change ICC profiles, white point, color calibration or HDR.
- The app retries after a lost connection and listens for Windows resume and device changes. A resume notification was simulated during testing. Physical cable and dock combinations still need testing.
- Preferences live under `HKCU\Software\NitSail`. Enabling startup adds one `NitSail` value under the current user's Run key. Disable it before moving or deleting the app. No network requests, telemetry, saved device serials or background service.

## Build and test

Use Windows x64 with .NET Framework 4.8, Windows SDK 10.x (including Windows.winmd) and PowerShell. From the repository root run

```powershell
.\build.ps1 -Test
.\build.ps1
.\bin\NitSail.exe
```

The tests above require no display. Optional hardware checks after building tests

```powershell
.\bin\Checks.exe --read
.\bin\Checks.exe --roundtrip
```

The latter briefly changes brightness by two points and restores the original raw value in a finally block. Close other display controllers first. Run `NitSail.exe --demo --en` to render a sample panel to `preview.png` next to the executable without opening any device. Omit `--en` for Chinese or add `--settings` for the preferences panel. The images in this repository use simulated readings.

## Credits and license

MIT. Thanks to [Julius Zint's asdbctl](https://github.com/juliuszint/asdbctl) for documenting the HID feature report used here. See [THIRD-PARTY.txt](THIRD-PARTY.txt). The C# implementation uses Windows HID and WinRT directly. This is an independent community project, unaffiliated with Apple. Apple and Apple Studio Display are trademarks of Apple Inc., registered in the U.S. and other countries and regions.
