# Wi-Fi Share

JarvisDEX 2 adds a view-only screen viewer and two-way file exchange. This mode uses a phone companion instead of ADB. It does not require Developer options, USB debugging, root, scrcpy or a USB connection.

### First connection

1. Download **[JarvisDEX-win-x64.zip](https://github.com/CerealNose/JarvisDEX/releases/latest/download/JarvisDEX-win-x64.zip)** and **[JarvisDEX.apk](https://github.com/CerealNose/JarvisDEX/releases/latest/download/JarvisDEX.apk)** from the same [release](https://github.com/CerealNose/JarvisDEX/releases/latest). Verify the checksums. The Android package is signed by this project and is distributed directly through GitHub. It is not a Google Play listing.
2. Extract the Windows ZIP to a writable folder and open JarvisDEX.exe. Install the [Windows x64 .NET 8 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/8.0) if prompted. The Wi-Fi desktop opens automatically. Click **Pair phone** to restore the pairing panel. There is no scrcpy download in Wi-Fi mode.
3. Install the APK on your Android phone (Android 10 or later). If Android asks for permission to install from this source, review the prompt and revoke the installer permission after installation.
4. Connect the phone and PC to the same trusted local network. The PC may use Ethernet. Guest networks that isolate clients generally won't work.
5. In the companion, tap **Scan pairing code**. Grant camera access while using the app, and point it at the QR code on your own PC. The camera preview is decoded locally. Do not send anyone a screenshot of your pairing code.
6. Type the IPv4 address displayed on the phone into the Windows Wi-Fi window. Click **Connect** within two minutes. The message **Transfer check passed** confirms a temporary 64 KiB sample was written to the phone's cache, read back, deleted and compared with the original on Windows.

### Your Wi-Fi desktop

Drag the viewer by its title bar, maximize it or minimize it to the taskbar. Choose **Phone screen** to restore the viewer. **Start** searches your Wi-Fi tools. **Snapshot** saves a PNG of the current shared frame after you choose a destination. Minimizing does not stop sharing. Click the viewer’s X or Disconnect to end the link.

### Share only what you need

- **Screen:** Tap **Share screen** on the phone. Where Android offers a choice, select just one app for greater privacy. Android requires fresh consent for each new [screen capture](https://developer.android.com/media/grow/media-projection). This is a view-only JPEG stream with a maximum long edge of 1280 pixels. There is no audio, keyboard injection or remote control. A static picture may not produce new frames. Rotating the device can add letterboxing.
- **Stop:** Tap **Stop sharing** to keep file exchange active. **Disconnect** ends the session. Locking Android or background restrictions may stop capture. Close the receiver and lock Windows when stepping away.
- **Files:** Choose **Send file** on Windows or **Send a file** on Android. The other person must select **Save** and choose a destination. Send one file at a time, up to 16 MiB. A pending file stays in memory until saved, discarded where available, or the receiving process is closed. Treat incoming files as untrusted.
- **Reconnect:** Disconnect, generate a fresh QR code and scan again. The project does not store Wi-Fi pairing keys. The optional Remember phone address checkbox keeps the last successful LAN address in the local JarvisDEX preferences folder. Uncheck it to remove that address. The Windows USB device preference is separate.

### How pairing works

Windows creates a temporary TLS certificate and random single-session token. The QR contains the certificate fingerprint and token. After scanning, Android listens for a connection on the phone's Wi-Fi IPv4 address, TCP port 39827. The PC dials the phone so no inbound Windows listener is required. Windows takes the TLS server role on that socket. Android pins the certificate from the QR and sends the token inside the encrypted connection. The PC verifies it before accepting data. This protocol has not had an independent security review.

Use only a trusted LAN. Do not forward the port on your router. The Windows receiver accepts private IPv4 addresses only. If the connection fails, verify that the current address is correct, both devices are on the same LAN, the camera has permission and the pairing code has not expired. If Wi-Fi disconnects or the phone suspends the app, bring the companion to the foreground and pair again.

### Building the APK

Install JDK 17, Android SDK Platform 35 and Android Build Tools 35.0.0. Set ANDROID_HOME, JAVA_HOME and PATH. Keep a private signing keystore outside the repository. Set JARVISDEX_STORE_PASSWORD in the build environment, then run the following in PowerShell.

```powershell
.\companion\build.ps1 -KeyStore 'D:\private\your-signing-key.p12'
```

The build downloads ZXing core 3.5.3 from Maven Central, checks its SHA-256 and builds and signs `companion/build/JarvisDEX.apk`. Use your own key for your builds. Android updates must have the same signing identity as the installed APK.

The Android scanner uses [ZXing](https://github.com/zxing/zxing) under [Apache 2.0](ZXing.txt). Windows uses [QRCoder](https://github.com/codebude/QRCoder) under [MIT](QRCoder.txt).
