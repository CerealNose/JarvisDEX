# JarvisDEX

[![GitHub release](https://img.shields.io/github/v/release/CerealNose/JarvisDEX?style=for-the-badge&logo=github&color=6655cc)](https://github.com/CerealNose/JarvisDEX/releases/latest)
[![Windows x64 ZIP](https://img.shields.io/badge/Windows_x64-Download_ZIP-1671bc?style=for-the-badge)](https://github.com/CerealNose/JarvisDEX/releases/latest/download/JarvisDEX-win-x64.zip)
[![Android APK](https://img.shields.io/badge/Android-Download_APK-11734c?style=for-the-badge&logo=android)](https://github.com/CerealNose/JarvisDEX/releases/latest/download/JarvisDEX.apk)
[![GitHub release asset downloads](https://img.shields.io/github/downloads/CerealNose/JarvisDEX/total?logo=github&label=Release%20downloads&style=flat-square)](https://github.com/CerealNose/JarvisDEX/releases)

**Use your Android phone from Windows.** Pair over Wi-Fi to view your screen and exchange files without Developer options. USB Desktop is optional for independent app windows.

| | Wi-Fi Share | USB Desktop |
| --- | --- | --- |
| Setup | Android companion + Windows app, same LAN | Windows app + USB data cable |
| Developer options | No | USB debugging required |
| Screen | View a selected app or the phone display | Resizable app windows and phone mirroring |
| Mouse and keyboard | View only | Supported where Android permits |
| Files | Both directions, user-selected, up to 16 MiB each | Send files and browse phone Downloads |
| Get started | [Wi-Fi instructions](docs/WiFi.md) | [USB instructions](#usb-desktop) |

**[Release notes and checksums](https://github.com/CerealNose/JarvisDEX/releases/latest)** · [Quick guide](Guide.txt) · [Build from source](#build-from-source)

## Wi-Fi Share

Install both downloads above. Windows opens the Wi-Fi desktop by default. You do not need to install scrcpy or ADB. Select **Pair phone** if the viewer is minimized. Scan the QR code with the companion, type the phone address into the PC and click **Connect**. To share a screen, approve the Android prompt. You can send files without sharing your screen.

Move, minimize or maximize the viewer within the desktop. **Send file**, **Inbox** and **Snapshot** are on the desktop and taskbar. **Snapshot** saves the currently shared frame to a PNG you choose. The Wi-Fi desktop shows sharing tools, not a launcher for Android apps. Control apps on the phone.

The PC can be on Ethernet. Both devices need to be on the same trusted network. No USB connection or inbound Windows firewall rule is required. [Pairing, privacy, limits and APK build instructions](docs/WiFi.md).

## USB Desktop

For advanced users only. Close the Wi-Fi session and choose **Settings → USB Desktop setup**. To switch back, close Android app windows and select **Settings → Wi-Fi Share**. Connection mode is remembered locally.

![JarvisDEX desktop with labelled Android shortcuts and a taskbar](docs/desktop.png)

### What you need for USB

- A 64-bit Windows PC with the [Microsoft .NET 8 Desktop Runtime for Windows x64](https://dotnet.microsoft.com/en-us/download/dotnet/8.0). Choose **Desktop Runtime**, which includes WPF.
- An Android phone, a USB **data** cable and a PC you trust. USB Desktop requires USB debugging. No root, bootloader unlock or Shizuku service is needed.
- A network connection for the first download of [scrcpy 5.2](https://github.com/Genymobile/scrcpy/releases/tag/v5.2). Phone traffic uses the USB connection.
- Tested with Windows 11 and a POCO M8 5G running Android 16. Secondary display support, hardware video encoders and manufacturer restrictions vary.

### Set up USB in three steps

1. **Prepare the PC.** Extract the entire release ZIP into a writable folder and run `JarvisDEX.exe`. The executable is unsigned. Verify the release ZIP with the SHA-256 on the release page before opening it. The setup wizard offers to download the official Windows x64 scrcpy archive. It verifies a pinned SHA-256 before extracting the runtime beside JarvisDEX.
2. **Connect the phone.** Enable [Developer options and USB debugging](https://developer.android.com/studio/debug/dev-options). Usually this means tapping **Build number** seven times under **About phone**. Xiaomi devices can use the OS version instead. Unlock the phone, connect the cable and approve the debugging prompt only for a trusted computer.
3. **Choose the device.** Select your phone in the wizard and choose **Use this phone**, then **Open desktop**. If multiple phones are connected, check the last four characters of the serial number. The selection stays local. Run the wizard again from **Settings → USB Desktop setup**.

![Interactive setup with the scrcpy download option](docs/setup.png)

For an offline installation, extract the contents of the official scrcpy 5.2 Windows x64 ZIP into a folder named `runtime` beside JarvisDEX.exe. The expected files include `runtime/adb.exe`, `runtime/scrcpy.exe` and `runtime/scrcpy-server`.

## Using the desktop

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
| Send files | Drop files on the desktop or use **Start → Send files**. Copies go to the phone’s Download folder. Duplicate names get a suffix. |
| Save files on Windows | Open **Downloads**, then click a file and choose a destination. This view covers top-level files in Download only. |
| Auto-open on connection | Enable **Settings → Start at Windows sign-in**. The X hides the launcher in the tray. Double-click the tray icon to return, or choose Exit to stop monitoring. |

Use Windows Snap to arrange the separate app windows. Start at 720p with one app on lower-powered phones. Some apps move their existing task between displays. Save your work before unplugging, since Android may close or move a task when a display goes away.

## Privacy and limitations

**Lock Windows when you leave the PC.** A secondary display can still show app content after the handset locks. Use **Win + L**, exit JarvisDEX or disconnect. After rebooting, unlock the phone once before connecting. A phone lock is not a reliable desktop privacy lock.

ADB gives an authorized computer broad access to the phone. Do not use shared computers you do not trust. Disable USB debugging or revoke debugging authorizations from Developer options when finished. Exiting JarvisDEX does not revoke ADB access.

- JarvisDEX keeps the selected device ID, pinned package names, display preference and wallpaper path in `%LOCALAPPDATA%\JarvisDEX`. Optional sign-in launch uses the current user's Windows Run key.
- App icons are read into memory on connection. A small helper runs under the Android shell and JarvisDEX requests removal of its temporary JAR afterward. USB mode does not install the Wi-Fi companion. An interrupted transfer can leave a temporary file.
- App audio stays on the phone. Automatic clipboard synchronization is disabled. Dropping an APK directly onto a scrcpy window can trigger installation. Use the JarvisDEX desktop for ordinary file transfers.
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

For the Android APK, see [Building the APK](docs/WiFi.md#building-the-apk). The following instructions build the Windows app.

Use Windows x64, PowerShell, .NET 8 SDK, JDK 17 with `javac` on PATH, Android SDK Platform 35 and Build Tools 35.0.0. Set `ANDROID_HOME` to the Android SDK directory.

```powershell
git clone https://github.com/CerealNose/JarvisDEX.git
cd JarvisDEX
.\build.ps1
```

The script compiles the Java helper, converts it to DEX with D8, publishes the WPF application and writes `build/JarvisDEX-win-x64.zip` with its checksum. For nonstandard SDK folders pass `-PlatformJar` and `-D8`. The supplied icon and wallpaper are ready to use. Optional artwork generators under `tools/` require Python, NumPy and Pillow.

### How it works

- `src/Main.cs` manages the tray, device polling, scrcpy processes and ADB transfers.
- `src/Main.xaml` and `src/Desktop.cs` implement the desktop, search, taskbar, wallpaper and shortcuts.
- `src/Setup.cs` handles the runtime download, checksum check and device picker.
- `android/JarvisIcons.java` asks Android's package manager for app drawables. It uses an internal Android API that may differ between versions.
- [scrcpy](https://github.com/Genymobile/scrcpy) supplies virtual displays and input. JarvisDEX starts a separate process for each window. The upstream archive is downloaded separately and retains its own licenses.

- `src/WifiWindow.cs` provides the QR pairing and Wi-Fi receiver. The Android scanner, file exchange and screen capture service live in `companion/`. See [third-party notices](docs/WiFi.md#building-the-apk).
