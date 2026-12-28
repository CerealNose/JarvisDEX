# JarvisDEX · USB desktop

[![Windows x64](https://img.shields.io/badge/Windows-x64-0078D4)](https://github.com/CerealNose/JarvisDEX/releases/latest) [![Release](https://img.shields.io/github/v/release/CerealNose/JarvisDEX)](https://github.com/CerealNose/JarvisDEX/releases/latest) [![Downloads](https://img.shields.io/github/downloads/CerealNose/JarvisDEX/total)](https://github.com/CerealNose/JarvisDEX/releases) [![Join Jarvis Pocket Works Testers](https://img.shields.io/badge/Join-Jarvis_Pocket_Works_Testers-673AB7?logo=googlegroups&logoColor=white)](https://groups.google.com/g/jarvis-pocket-works-testers)

Open Android apps in resizable windows on your PC over USB. Your phone runs the apps. JarvisDEX provides a desktop, a searchable Start menu, a taskbar and file transfers on your PC.

**[Download JarvisDEX for Windows x64](https://github.com/CerealNose/JarvisDEX/releases/latest/download/JarvisDEX-win-x64.zip)** · [Release notes and checksum](https://github.com/CerealNose/JarvisDEX/releases/latest) · [Quick guide](Guide.txt)

![Opening the Android calculator in its own window on the JarvisDEX desktop](docs/demo.gif)

## Quick start

1. Install the [.NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) if you don't have it.
2. [Download JarvisDEX](https://github.com/CerealNose/JarvisDEX/releases/latest/download/JarvisDEX-win-x64.zip), right-click the ZIP and choose **Extract All**.
3. Turn on **USB debugging** on your phone and connect it with a USB data cable.
4. Open `JarvisDEX.exe` and follow the setup guide. If Windows shows a warning, see [Windows protected your PC](#windows-protected-your-pc).
5. Tap **Allow** on your phone, choose it in the guide and select **Open desktop**. Click an app to open it in its own window.

New to USB debugging? The [full setup steps](#set-up-in-three-steps) explain where to find it.

## What you need

- A 64-bit Windows PC with the [Microsoft .NET 10 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Choose **Desktop Runtime**, which includes WPF.
- An Android phone, a USB **data** cable and a PC you trust. This version requires USB debugging. No root, bootloader unlock or Shizuku service is needed.
- A network connection for the first download of [scrcpy 5.2](https://github.com/Genymobile/scrcpy/releases/tag/v5.2). Phone traffic uses the USB connection.
- Tested with Windows 11 and a POCO M8 5G running Android 16. Secondary display support, hardware video encoders and manufacturer restrictions vary.

## Set up in three steps

1. **Prepare the PC.** Extract the entire release ZIP into a writable folder and run `JarvisDEX.exe`. The app is unsigned, so [Windows may show a warning](#windows-protected-your-pc). The setup wizard offers to download the official Windows x64 scrcpy archive. It verifies a pinned SHA-256 before extracting the runtime beside JarvisDEX.
2. **Connect the phone.** Enable [Developer options and USB debugging](https://developer.android.com/studio/debug/dev-options). Usually this means tapping **Build number** seven times under **About phone**. Xiaomi devices can use the OS version instead. Unlock the phone, connect the cable and approve the debugging prompt only for a trusted computer.
3. **Choose the device.** Select your phone in the wizard and choose **Use this phone**, then **Open desktop**. If multiple phones are connected, check the last four characters of the serial number. The selection stays local. Run the wizard again from **Settings → Quick setup / choose phone**.

![Interactive setup with the scrcpy download option](docs/setup.png)

For an offline installation, extract the contents of the official scrcpy 5.2 Windows x64 ZIP into a folder named `runtime` beside JarvisDEX.exe. The expected files include `runtime/adb.exe`, `runtime/scrcpy.exe` and `runtime/scrcpy-server`.

### Windows protected your PC

Windows can show this message because JarvisDEX is not signed with a paid certificate. Check that your download is the real one before you continue:

1. Open PowerShell in the folder that contains the ZIP and run:

   ```powershell
   Get-FileHash .\JarvisDEX-win-x64.zip
   ```

2. Compare the result with the SHA-256 on the [release page](https://github.com/CerealNose/JarvisDEX/releases/latest). Capital and small letters don't matter.
3. If they match, choose **More info**, then **Run anyway**. If they don't match, delete the file and download it again from this page.

Some work or school PCs block unsigned apps completely. JarvisDEX can't run there unless the administrator allows it.

## Avoid repeated unlocks

1. Unlock your phone and connect it by USB. Wait for **USB connected**.
2. Click the gear on the taskbar and enable **Keep phone awake over USB**. The preference is saved on this PC. It is off by default on new installations.
3. Leave the desktop or an app window open. JarvisDEX runs one control-only scrcpy session to prevent idle sleep while charging. The screen may stay lit. Reduce brightness if needed.
4. Before walking away, lock the phone manually and press **Win + L**. Windows lock pauses keep awake. To end it, uncheck the option, exit from the tray or unplug the cable. Android normally restores its previous charging behavior when the session ends.

This setting cannot unlock a locked phone, bypass an app PIN or override device policies. After a reboot or manual lock, unlock the phone yourself. If the PC crashes, disconnect the cable and check **Developer options > Stay awake** on Android.

## Using the desktop

Press **Ctrl + K** to open Start. The Desktop tab shows pinned apps. Switch to All apps to search everything available on the connected phone.

![JarvisDEX Start menu with the Desktop tab and resolution controls](docs/start.png)

The screenshots use a sample layout with default shortcuts. Your icons and app names come from your phone.

| Action | How |
| --- | --- |
| Find an app | Click **Start** or press **Ctrl + K**. Search by name or Android package ID. Enter opens the first result. |
| Arrange shortcuts | Right-click an app to add or remove its desktop shortcut. Drag one shortcut onto another to reorder the grid. Removing a shortcut leaves the Android app installed. |
| Switch apps | The first five desktop shortcuts are on the taskbar. Running apps have a mint indicator. Click to restore, right-click to close. Scroll the taskbar to reach extra windows. |
| Return to the desktop | Click **Show desktop** beside the search button to minimize JarvisDEX app windows. |
| Change wallpaper | Right-click the background and choose a picture or restore the supplied dusk landscape. |
| Change resolution | Open Start and select 720p, 1080p, 1440p or Portrait. Reopen the app for the change to take effect. |
| Use full screen | **F11** toggles the desktop. **Left Alt + F** toggles a scrcpy app window. Right-click inside an Android window for Back. |
| Mirror the main screen | Click the phone icon on the taskbar. Use this when an app cannot run on a secondary display. |
| Send files | Drop files on the desktop or use **Start → Send files**. Copies go to the phone’s Download folder. Duplicate names get a suffix. A progress bar shows how much is copied, and **Cancel** stops the copy. |
| Save files on Windows | Open **Downloads**, then click a file and choose a destination. This view covers top-level files in Download only. |
| Hear phone sound on the PC | Turn on **Settings → Play phone sound on this PC**. All phone sound plays through the PC, and not on the phone, while an app window is open. It needs Android 11 or later and is off by default. |
| Get updates | An **Update** button appears on the taskbar when a newer version is on GitHub. It opens the release page and never installs anything by itself. |
| Auto-open on connection | Enable **Settings → Start at Windows sign-in**. The X hides the launcher in the tray. Double-click the tray icon to return, or choose Exit to stop monitoring. |

Use Windows Snap to arrange the separate app windows. Start at 720p with one app on lower-powered phones. Some apps move their existing task between displays. Save your work before unplugging, since Android may close or move a task when a display goes away.

## Upgrading

Version 3.2 and later need the [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0). Earlier versions used .NET 8, which Microsoft no longer supports.

Choose **Exit** from the JarvisDEX tray icon, then extract the new version into a fresh folder. The setup guide will offer to download scrcpy again. To skip that, copy the `runtime` folder from your old version. Your shortcuts and settings are kept. If you use **Start at Windows sign-in**, turn it off and on again in the new version so Windows opens the right copy.

If you used a wireless preview (version 2), JarvisDEX is now USB only. Turn off JarvisDEX PC control in Android Accessibility, then uninstall the companion app from your phone.

## Privacy and limitations

**Lock Windows when you leave the PC.** A secondary display can still show app content after the handset locks. Use **Win + L**, exit JarvisDEX or disconnect. After rebooting, unlock the phone once before connecting. A phone lock is not a reliable desktop privacy lock.

ADB gives an authorized computer broad access to the phone. Do not use shared computers you do not trust. Disable USB debugging or revoke debugging authorizations from Developer options when finished. Exiting JarvisDEX does not revoke ADB access.

- JarvisDEX keeps the selected device ID, pinned package names, display preference, keep-awake, sound and update preferences and wallpaper path in `%LOCALAPPDATA%\JarvisDEX`. Optional sign-in launch uses the current user's Windows Run key.
- App icons are read into memory on connection. A small helper runs under the Android shell and JarvisDEX requests removal of its temporary JAR afterward. No companion APK is installed. An interrupted transfer can leave a temporary file.
- App audio stays on the phone unless you turn on **Play phone sound on this PC**. That option plays sound from every app, including notifications, not just the open window. Automatic clipboard synchronization is disabled. Dropping an APK directly onto a scrcpy window can trigger installation. Use the JarvisDEX desktop for ordinary file transfers.
- JarvisDEX checks GitHub for a new version when it starts and once a day. The request contains no phone or account details, but GitHub can see your IP address. Turn it off with **Settings → Check for updates**.
- No JarvisDEX account, analytics service or cloud relay is used. Phone apps still use their own networks as usual.
- Protected video or secure apps may display a blank window. Some manufacturers restrict simulated input. JarvisDEX does not bypass these controls.
- To uninstall, disable sign-in launch, exit from the tray and delete the extracted folder. Remove the local preferences folder if you want to forget the device and desktop layout.

## Troubleshooting

| Symptom | Try this |
| --- | --- |
| No phone in the wizard | Use another USB port or data cable. Check the device manufacturer's [Windows USB driver](https://developer.android.com/studio/run/oem-usb). |
| Waiting for approval | Unlock the device and check its debugging prompt. Verify that the PC is yours before accepting. |
| App list or icons are missing | Unlock once, then use **Settings → Refresh apps and icons**. Generic symbols are used when Android does not expose icons. |
| App opens on the handset or a window is blank | Try phone mirroring. For encoder errors, close other windows and lower the resolution. |
| Desktop opens but input fails | Check the device's USB input restrictions. Some Xiaomi models have a separate security setting for simulated input. |
| Wizard cannot download scrcpy | Verify access to GitHub, use a writable folder, or follow the offline setup above. Never ignore a checksum mismatch. |

## Build from source

Use Windows x64, PowerShell, .NET 10 SDK, JDK 17 with `javac` on PATH, Android SDK Platform 35 and Build Tools 35.0.0. Set `ANDROID_HOME` to the Android SDK directory.

```powershell
git clone https://github.com/CerealNose/JarvisDEX.git
cd JarvisDEX
.\build.ps1
```

The script compiles the Java helper, converts it to DEX with D8, publishes the WPF application and writes `build/JarvisDEX-win-x64.zip` with its checksum. For nonstandard SDK folders pass `-PlatformJar` and `-D8`. The supplied icon and wallpaper are ready to use. Optional artwork generators under `tools/` require Python, NumPy and Pillow.

### How it works

- `src/Main.cs` manages the tray, device polling, scrcpy processes and ADB transfers.
- `src/Main.xaml` and `src/Desktop.cs` implement the desktop, search, taskbar, wallpaper and shortcuts.
- `src/Transfer.cs`, `src/Sound.cs` and `src/Updates.cs` handle file progress, phone sound and the update notice.
- `src/Setup.cs` handles the runtime download, checksum check and device picker.
- `android/JarvisIcons.java` asks Android's package manager for app drawables. It uses an internal Android API that may differ between versions.
- [scrcpy](https://github.com/Genymobile/scrcpy) supplies virtual displays and input. JarvisDEX starts a separate process for each window. The upstream archive is downloaded separately and retains its own licenses.

## License

[MIT](LICENSE). scrcpy is downloaded separately and has its own license.
