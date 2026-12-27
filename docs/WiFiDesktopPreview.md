# Wi-Fi desktop preview • 2.2

Install the matching **2.2 builds on both devices**. Android 10 or later and the Windows x64 .NET 8 Desktop Runtime are required. You can update the official JarvisDEX 2.0 companion in place. No USB cable, debugging privileges, Shizuku, accessibility service or Android screen capture is needed for app icons.

1. Extract the new Windows preview into its own folder. Exit the old launcher from the tray, then run JarvisDEX.exe. Connect both devices to the same trusted LAN.
2. Using the companion, scan the code displayed by the PC. Type the phone address on the PC and click **Connect**.
3. On Android, tap **Share app icons** and review the prompt. Choose **Share apps** to send launcher names, package IDs and icons to this PC. The viewer minimizes when the desktop is ready.
4. Use **Start** or **Ctrl + K** to search. Right-click to add or remove a shortcut. Drag shortcuts to reorder the desktop. The first five appear in the taskbar. Start also contains the Wi-Fi tools. Click the Wi-Fi symbol to reopen the viewer.
5. Leave JarvisDEX in front on your unlocked phone and click a shortcut. Android opens that app **on the phone**. Return to JarvisDEX on Android before opening another shortcut. If desired, start separate screen sharing to see phone activity on the PC. A single-app capture only shows the chosen app. Android still handles touch and typing.
6. Tap **Stop sharing app icons** or disconnect to clear the desktop. Share again to refresh the list. Camera access is for QR scanning. A session does not grant permission to read private app content.

The app queries launchable activities in the current profile rather than requesting full package visibility. Only visible apps are available. A package with multiple launchers appears once. Android or the manufacturer can hide or restrict apps. The Windows app decodes the transmitted PNGs into memory and does not write an icon cache. If you change your pinned shortcuts, Windows saves their package IDs to the local JarvisDEX preferences in wifi-pins.txt.

Wi-Fi mode is a launcher with optional view-only sharing. It does not run Android apps in independent PC windows. The USB feature set is separate.

Android 2.2.1 uses a connected-device foreground service while icons are shared. It declares the Android network-state permission required for this type of session. It does not change your network settings. Stop icon sharing or disconnect to end the service.
