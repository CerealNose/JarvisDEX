using System;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Threading;
using System.Threading.Tasks;

public partial class PanelWindow
{
    const string Release = "https://github.com/Genymobile/scrcpy/releases/download/v5.2/scrcpy-win64-v5.2.zip";
    const string Digest = "F5F70ED1F7FA09577F1B6D79743623BFD52F325C5E4D3C37EEC6771D8234E0FA";
    static string phoneFile = Path.Combine(prefs, "device.txt");
    static string Device = "";
    static bool IsUsbId(string id) => Regex.IsMatch(id, @"\A[A-Za-z0-9_.-]+\z") && !id.StartsWith("emulator-") && !id.Contains("_adb-tls-");
    bool settingUp, installing;
    int page;
    Dictionary<string, string> devices = new();
    static bool HasRuntime() => new[] { "adb.exe", "scrcpy.exe", "scrcpy-server" }.All(n => File.Exists(Path.Combine(bin, n)));
    void InitializeSetup()
    {
        if (File.Exists(phoneFile)) { var saved=File.ReadAllText(phoneFile).Trim(); if(IsUsbId(saved)) Device=saved; }
        if (!HasRuntime() || Device == "") { Show(); BeginSetup(); }
    }
    void BeginSetup()
    {
        if (transfer || sessions.Count > 0 || refreshing) { Say("Finish transfers and close phone windows before setup."); return; }
        HideStart(); settingUp = true; StopAwake(); Guide.Visibility = Visibility.Visible; page = 0; Page();
    }
    void Page()
    {
        SetupNext.IsEnabled = true; SetupBack.IsEnabled = page > 0; SetupLater.IsEnabled = true;
        Step.Text = "JARVISDEX    /    QUICK SETUP                                 " + (page + 1) + "  OF  3";
        PhonePicker.Visibility = page == 1 ? Visibility.Visible : Visibility.Collapsed;
        if (page == 0)
        {
            SetupTitle.Text = "Connect your Android phone";
            SetupText.Text = "Use a data cable and a trusted Windows PC. On your phone, enable Developer options by tapping Build number seven times. On Xiaomi, tap the OS version instead. Then enable USB debugging in Developer options.";
            SetupStatus.Text = HasRuntime() ? "Ready  •  scrcpy and ADB detected on this PC." : "Next, download scrcpy 5.2 for Windows from Genymobile on GitHub. JarvisDEX checks the archive’s SHA-256 before extracting it locally.";
            SetupNext.Content = HasRuntime() ? "Find my phone" : "Download scrcpy";
        }
        else if (page == 1)
        {
            SetupTitle.Text = "Choose your phone";
            SetupText.Text = "Unlock your phone and approve the USB debugging prompt only if this is your computer. Select the device to remember for automatic connections. Disconnect any devices you don’t recognise.";
            SetupStatus.Text = "Looking for an authorised phone…"; SetupNext.Content = "Use this phone"; SetupNext.IsEnabled = false; devices.Clear(); PhonePicker.Items.Clear(); _ = Scan();
        }
        else
        {
            SetupTitle.Text = "Your desktop is ready";
            SetupText.Text = "Press Ctrl + K to find apps. Right-click an app to pin it. To prevent idle locking, choose Settings > Keep phone awake over USB and unlock once. The phone screen can stay lit.";
            SetupStatus.Text = "Privacy tip  •  Lock the phone manually and press Win + L before leaving. Windows lock pauses keep awake.";
            SetupNext.Content = "Open desktop";
        }
    }
    bool scanning;
    async Task Scan()
    {
        if (scanning || page != 1 || !settingUp) return; scanning = true;
        try
        {
            var data = await Run(12, "adb", "devices", "-l"); if (page != 1 || !settingUp) return;
            var current = new Dictionary<string, string>();
            foreach (string line in data.Split('\n'))
            {
                var m = Regex.Match(line, @"^([A-Za-z0-9_.-]+)\s+device\b"); if (!m.Success) continue;
                var id = m.Groups[1].Value;
                if (!IsUsbId(id)) continue;
                string model = Regex.Match(line, @"model:(\S+)").Groups[1].Value.Replace('_', ' ');
                current[id] = (model == "" ? "Android" : model) + "   •   …" + id[Math.Max(0, id.Length - 4)..];
            }
            if (!devices.SequenceEqual(current))
            {
                devices = current; PhonePicker.Items.Clear();
                foreach (var kv in devices) PhonePicker.Items.Add(new ComboBoxItem { Content = kv.Value, Tag = kv.Key });
                if (devices.Count == 1) PhonePicker.SelectedIndex = 0;
            }
            SetupNext.IsEnabled = PhonePicker.SelectedIndex >= 0;
            SetupStatus.Text = devices.Count > 0 ? "Ready  •  Select a phone to continue." : data.Contains("unauthorized") ? "Waiting for approval. Check your phone for a USB prompt." : "No phone found. Try another cable, USB port or your phone manufacturer’s USB driver. Checking again automatically.";
        }
        catch (Exception ex) { SetupStatus.Text = ex.Message; }
        finally { scanning = false; }
    }
    // HttpClient.Timeout stops at the response headers here, so the download needs its own stall limit.
    static async Task CopyOrStall(Stream from, Stream to, TimeSpan limit)
    {
        using var cts = new CancellationTokenSource();
        var buffer = new byte[81920];
        try
        {
            while (true)
            {
                cts.CancelAfter(limit);
                int n = await from.ReadAsync(buffer, cts.Token);
                if (n == 0) return;
                await to.WriteAsync(buffer.AsMemory(0, n), cts.Token);
            }
        }
        catch (OperationCanceledException) { throw new Exception("The download stalled. Check your connection and try again."); }
    }
    async Task InstallTools()
    {
        string folder = Path.Combine(root, "setup-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(4) };
            using var response = await client.GetAsync(Release, HttpCompletionOption.ResponseHeadersRead); response.EnsureSuccessStatusCode();
            string zip = Path.Combine(folder, "scrcpy.zip");
            using (var stream = File.Create(zip)) { using var body = await response.Content.ReadAsStreamAsync(); await CopyOrStall(body, stream, TimeSpan.FromSeconds(30)); }
            using (var f = File.OpenRead(zip)) if (Convert.ToHexString(await SHA256.HashDataAsync(f)) != Digest) throw new Exception("Archive checksum mismatch. Nothing installed.");
            await Task.Run(() => ZipFile.ExtractToDirectory(zip, folder));
            string source = Path.Combine(folder, "scrcpy-win64-v5.2");
            Directory.CreateDirectory(bin);
            foreach (string path in Directory.GetFiles(source)) File.Copy(path, Path.Combine(bin, Path.GetFileName(path)), true);
            if (!HasRuntime()) throw new Exception("Missing runtime files. Try extracting the ZIP manually.");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
    }
    async void NextPage(object sender, RoutedEventArgs e)
    {
        if (page == 0 && !HasRuntime())
        {
            installing = true; SetupNext.IsEnabled = SetupLater.IsEnabled = false; SetupStatus.Text = "Downloading and verifying scrcpy…";
            try { await InstallTools(); }
            catch (Exception ex) { SetupStatus.Text = "Setup failed. " + ex.Message; return; }
            finally { installing = false; SetupNext.IsEnabled = SetupLater.IsEnabled = true; }
        }
        if (page == 1 && PhonePicker.SelectedItem == null) return;
        if (page < 2) { page++; Page(); return; }
        if (PhonePicker.SelectedItem is not ComboBoxItem phone) return;
        try
        {
            File.WriteAllText(phoneFile, (string)phone.Tag); Device = (string)phone.Tag; ready = false; epoch++; apps.Clear(); downloads.Clear(); icons.Clear(); Query.Clear(); Draw();
            EndSetup(); await Check();
        }
        catch (Exception ex) { SetupStatus.Text = ex.Message; }
    }
    void EndSetup() { settingUp = false; Guide.Visibility = Visibility.Collapsed; KeyboardFocus(); }
    void KeyboardFocus() { System.Windows.Input.Keyboard.ClearFocus(); }
    void Later(object sender, RoutedEventArgs e) { if (!installing) EndSetup(); }
    void BackPage(object sender, RoutedEventArgs e) { if (page > 0) { page--; Page(); } }
}
