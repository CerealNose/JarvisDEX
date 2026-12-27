using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;
using Microsoft.Win32;

class Dock
{
    static Mutex mutex;
    [STAThread]
    public static void Main(string[] args)
    {
        mutex = new Mutex(true, @"Local\JarvisDEX_Instance", out bool first);
        if (!first) { try { EventWaitHandle.OpenExisting(@"Local\JarvisDEX_Show").Set(); } catch { } return; }
        var app = new Application();
        var win = new PanelWindow();
        app.MainWindow = win;
        if (!args.Contains("--tray")) win.Show();
        app.Run();
    }
}
public partial class PanelWindow : Window
{
    const string ShowEvent = @"Local\JarvisDEX_Show";
    static string root = AppContext.BaseDirectory, bin = Path.Combine(root, "runtime"), prefs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JarvisDEX");
    string pinfile = Path.Combine(prefs, "pins.txt"), screenfile = Path.Combine(prefs, "screen.txt");
    string[] sizes = { "1280x720/160", "1920x1080/200", "2560x1440/260", "900x1600/280" };
    string[] labels = { "720p  ▾", "1080p  ▾", "1440p  ▾", "Portrait  ▾" };
    List<string> pins = new() { "com.android.chrome", "com.google.android.apps.nbu.files", "com.google.android.apps.photos", "com.google.android.calculator", "com.google.android.apps.docs", "com.android.vending", "com.google.android.calendar", "com.google.android.deskclock", "com.google.android.contacts", "com.android.settings", "com.google.android.gm", "com.google.android.apps.maps" };
    Dictionary<string, string> apps = new();
    Dictionary<string, Process> sessions = new();
    List<string> downloads = new();
    Forms.NotifyIcon tray;
    EventWaitHandle signal = new(false, EventResetMode.AutoReset, ShowEvent);
    System.Windows.Threading.DispatcherTimer timer = new();
    bool busy, ready, exit, transfer, refreshing;
    int res = 1, epoch;
    DateTime appsRetry;
    Button view;
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int n);
    static SolidColorBrush ColorOf(string s) => new((Color)ColorConverter.ConvertFromString(s));
    public PanelWindow()
    {
        InitializeComponent();

        Directory.CreateDirectory(prefs);
        if (File.Exists(pinfile)) pins = File.ReadAllLines(pinfile).Distinct().ToList();
        if (File.Exists(screenfile) && int.TryParse(File.ReadAllText(screenfile), out int n) && n >= 0 && n < sizes.Length) res = n;
        Quality.Content = labels[res]; view = All; InitDesktop();
        tray = new Forms.NotifyIcon { Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath), Text = "JarvisDEX • Waiting for Android", Visible = true, ContextMenuStrip = new Forms.ContextMenuStrip() };
        tray.ContextMenuStrip.Items.Add("Open JarvisDEX", null, (_, _) => Reveal());
        tray.ContextMenuStrip.Items.Add("Exit", null, (_, _) => Quit());
        tray.DoubleClick += (_, _) => Reveal();
        Closing += (_, e) => { if (!exit) { e.Cancel = true; Hide(); } };
        Closed += (_, _) => { tray.Dispose(); timer.Stop(); };
        PreviewKeyDown += (_, e) => { if (settingUp) return; if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control) { Open(All); e.Handled = true; } if (e.Key == Key.Escape) { if (Launcher.IsVisible) HideStart(); else if (full) Full(null, null); } if (e.Key == Key.Enter && Query.IsFocused && Cards.Children.OfType<Button>().FirstOrDefault() is Button b) b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); };
        DragOver += (_, e) => { e.Effects = ready && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None; e.Handled = true; };
        Drop += async (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) await Upload(paths); };
        Scroll.SizeChanged += (_, _) => LayoutCards();
        InitAwake(); InitSound(); InitializeSetup();
        timer.Interval = TimeSpan.FromSeconds(3); timer.Tick += async (_, _) => { ClockTick(); if (signal.WaitOne(0)) Reveal(); _ = CheckUpdates(); await Check(); }; timer.Start();
        Send.IsEnabled = Mirror.IsEnabled = false; Draw(); Loaded += (_, _) => Draw(); Dispatcher.InvokeAsync(async () => await Check());
    }
    void Reveal() { Show(); if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); }
    void Quit() { if (transfer) { Reveal(); Say("Wait for the file copy to finish, or cancel it, before exiting."); return; } exit = true; StopAwake(); StopSound(); foreach (var p in sessions.Values.ToArray()) try { p.CloseMainWindow(); } catch { } Close(); Application.Current.Shutdown(); }
    static ProcessStartInfo StartInfo(string exe, params string[] args)
    {
        var si = new ProcessStartInfo(Path.Combine(bin, exe + ".exe")) { WorkingDirectory = bin, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        si.Environment["ADB"] = Path.Combine(bin, "adb.exe");
        foreach (var s in args) si.ArgumentList.Add(s);
        return si;
    }
    static async Task<string> Run(int sec, string exe, params string[] args)
    {
        using var p = Process.Start(StartInfo(exe, args));
        var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(sec));
        try { await p.WaitForExitAsync(cts.Token); } catch (OperationCanceledException) { try { p.Kill(); } catch { } throw new Exception("USB timed out. Check the cable and unlock your Android."); }
        string a = await stdout, b = await stderr;
        if (p.ExitCode != 0) throw new Exception((b + "\n" + a).Trim().Split('\n').LastOrDefault() ?? "USB command failed.");
        return a;
    }
    static Task<string> Adb(params string[] args) => Run(600, "adb", new[] { "-s", Device }.Concat(args).ToArray());
    async Task Check()
    {
        if (settingUp) { await Scan(); return; }
        if (!HasRuntime() || Device == "") { Status.Text = "Setup needed"; return; }
        if (busy) return; busy = true;
        try
        {
            string list = await Run(7, "adb", "devices", "-l");
            var line = list.Split('\n').FirstOrDefault(s => s.StartsWith(Device + "\t") || s.StartsWith(Device + " "));
            bool ok = line != null && Regex.IsMatch(line, @"^\S+\s+device\b");
            if (!ok)
            {
                Model.Text = "Android"; if (ready) { epoch++; apps.Clear(); icons.Clear(); downloads.Clear(); Query.Clear(); }
                ready = false; Mirror.IsEnabled = Send.IsEnabled = false;
                Status.Text = line == null ? "Disconnected" : "Allow USB";
                tray.Text = "JarvisDEX • " + Status.Text; Draw(); return;
            }
            if (!ready)
            {
                ready = true; epoch++; Mirror.IsEnabled = Send.IsEnabled = true; Status.Text = "USB connected"; tray.Text = "JarvisDEX • Android connected";
                Reveal();
                try
                {
                    string market = (await Run(6, "adb", "-s", Device, "shell", "getprop", "ro.product.marketname")).Trim();
                    if (market.Length == 0) market = (await Run(6, "adb", "-s", Device, "shell", "getprop", "ro.product.model")).Trim();
                    Model.Text = market.Length > 0 ? market : "Android";
                }
                catch { Model.Text = "Android"; }
                await RefreshData();
            }
            else if (apps.Count == 0 && DateTime.UtcNow >= appsRetry) await RefreshData();
        }
        catch (Exception e) { Say(e.Message); }
        finally { busy = false; SyncAwake(); SyncSound(); }
    }
    // scrcpy pads names to 30 characters. Longer names put the package on the next, indented line.
    static Dictionary<string, string> ParseApps(string data)
    {
        var found = new Dictionary<string, string>();
        foreach (Match m in Regex.Matches(data, @"(?m)^ [*-] (?:(?<n>.{30,}?)\r?\n {34}|(?<n>.{29} ) )(?<p>[a-zA-Z0-9_.]+)[ \t]*\r?$")) found[m.Groups["p"].Value] = m.Groups["n"].Value.Trim();
        return found;
    }
    async Task RefreshData()
    {
        if (!ready || refreshing || settingUp) return; refreshing = true; int gen = epoch;
        try
        {
            Say("Reading apps from your phone…");
            var data = await Run(30, "scrcpy", "-s", Device, "--list-apps");
            if (gen != epoch) return;
            var found = ParseApps(data);
            if (found.Count == 0) throw new Exception("Unlock the phone, then select Refresh.");
            apps = found; Draw(); if (view == Files) await ReadFiles(); await FetchIcons(gen);
        }
        catch (Exception e) { Say(e.Message); }
        finally { refreshing = false; appsRetry = DateTime.UtcNow.AddSeconds(10); }
    }
    async void Reload(object s, RoutedEventArgs e) { if (!ready) await Check(); else await RefreshData(); }
    void ShowMirror(object s, RoutedEventArgs e) => Launch("mirror", "Phone");
    async void Launch(string k, string name)
    {
        HideStart(); if (!ready || settingUp) return;
        if (sessions.TryGetValue(k, out var old) && !old.HasExited) { old.Refresh(); var h = old.MainWindowHandle; if (h != IntPtr.Zero) { ShowWindow(h, 9); SetForegroundWindow(h); } return; }
        var args = new List<string> { "-s", Device, "--no-clipboard-autosync", "--no-audio", "--max-fps=60", "--video-bit-rate=10M", "--window-title=" + name + "  |  JarvisDEX", "--push-target=/sdcard/Download/" };
        if (k != "mirror") { args.Add("--new-display=" + sizes[res]); args.Add("--start-app=" + k); args.Add("--no-vd-destroy-content"); args.Add(res == 3 ? "--window-height=680" : "--window-width=" + Math.Min(1100, (int)(SystemParameters.WorkArea.Width * .77))); }
        else args.Add("--window-height=" + Math.Min(800, (int)(SystemParameters.WorkArea.Height * .8)));
        Process p = null;
        try
        {
            p = Process.Start(StartInfo("scrcpy", args.ToArray())); sessions[k] = p; Draw(); Say("Opening " + name + "…");
            var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
            await p.WaitForExitAsync(); string log = await stderr + "\n" + await stdout;
            if (sessions.GetValueOrDefault(k) == p) sessions.Remove(k); SyncAwake(); SyncSound(); Draw();
            if (p.ExitCode == 2 || log.Contains("Device disconnected")) Say("Phone disconnected. " + name + " was closed.");
            else if (p.ExitCode != 0 || log.Contains("ERROR:")) { Say(name + " could not run in its own window. Try Mirror phone."); Note.ToolTip = log.Trim().Split('\n').TakeLast(5).Aggregate((a, b) => a + "\n" + b); }
        }
        catch (Exception e) { sessions.Remove(k); Say(e.Message); }
        finally { p?.Dispose(); }
    }

    async Task ReadFiles()
    {
        if (!ready) return; int gen = epoch;
        try
        {
            var a = await Adb("shell", "find /sdcard/Download -maxdepth 1 -type f -print0");
            if (gen != epoch) return;
            downloads = a.Split('\0').Where(s => s.StartsWith("/sdcard/Download/")).Select(s => s.Substring(17)).Where(s => s.Length > 0 && !s.StartsWith(".") && !s.Contains('/')).OrderBy(s => s).ToList();
            Draw();
        }
        catch (Exception e) { Say(e.Message); }
    }
    void SelectFiles(object s, RoutedEventArgs e)
    {
        HideStart(); var f = new Microsoft.Win32.OpenFileDialog { Multiselect = true, Title = "Send to Android • Download" };
        if (f.ShowDialog() == true) _ = Upload(f.FileNames);
    }
    async Task Upload(string[] paths)
    {
        if (transfer || !ready || paths == null || settingUp) return;
        var files = paths.Where(File.Exists).ToArray();
        if (files.Length == 0) { Say("Choose files to send. Folders are not supported."); return; }
        BeginTransfer(); int done = 0;
        try
        {
            foreach (var file in files)
            {
                string n = Path.GetFileName(file), dest = "/sdcard/Download/" + n;
                var a = await Adb("shell", "if [ -e " + Quote(dest) + " ]; then echo exists; else echo new; fi");
                if (a.Trim() != "new") dest = "/sdcard/Download/" + Path.GetFileNameWithoutExtension(n) + "-" + Guid.NewGuid().ToString("N")[..8] + Path.GetExtension(n);
                string label = "Sending " + n + (files.Length > 1 ? " (" + (done + 1) + " of " + files.Length + ")" : "");
                try { await CopyFile(label, new FileInfo(file).Length, () => PhoneSize(dest), "push", file, dest); }
                catch
                {
                    // dest did not exist before this push, so anything there is our partial copy.
                    try { await Run(10, "adb", "-s", Device, "shell", "rm -f " + Quote(dest)); } catch { }
                    throw;
                }
                done++;
            }
            if (view == Files) await ReadFiles();
            Say(done + " file(s) sent to Download. Existing files kept.");
        }
        catch (OperationCanceledException) { Say("Transfer canceled. " + done + " of " + files.Length + " file(s) sent."); }
        catch (Exception e) { Say("Transfer stopped. " + e.Message); }
        finally { EndTransfer(); }
    }
    async Task Receive(string f)
    {
        if (!ready || transfer || settingUp) return;
        var dialog = new Microsoft.Win32.SaveFileDialog { Title = "Save from Android", FileName = new string(f.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray()), OverwritePrompt = true };
        if (dialog.ShowDialog() != true || transfer || !ready) return;
        BeginTransfer(); string tmp = dialog.FileName + "." + Guid.NewGuid().ToString("N") + ".part", source = "/sdcard/Download/" + f;
        try
        {
            await CopyFile("Saving " + f, await PhoneSize(source), () => Task.FromResult(File.Exists(tmp) ? new FileInfo(tmp).Length : 0), "pull", source, tmp);
            File.Move(tmp, dialog.FileName, true); Say("Saved " + f);
        }
        catch (OperationCanceledException) { Say("Transfer canceled."); }
        catch (Exception e) { Say(e.Message); }
        finally { EndTransfer(); try { if (File.Exists(tmp)) File.Delete(tmp); } catch { } }
    }
    void ChangeSize(object s, RoutedEventArgs e)
    {
        var menu = new ContextMenu();
        for (int i = 0; i < sizes.Length; i++) { int n = i; var item = new MenuItem { Header = labels[i].Replace("  ▾", "") + "   " + sizes[i].Split('/')[0], IsChecked = res == i }; item.Click += (_, _) => { res = n; Quality.Content = labels[n]; File.WriteAllText(screenfile, n.ToString()); Say("Resolution applies to new windows."); }; menu.Items.Add(item); }
        menu.PlacementTarget = Quality; menu.IsOpen = true;
    }
    const string Startup = @"Software\Microsoft\Windows\CurrentVersion\Run";
    void Prefs(object s, RoutedEventArgs e)
    {
        var menu = new ContextMenu(); Choice(menu, "Quick setup / choose phone", BeginSetup);
        using var key = Registry.CurrentUser.OpenSubKey(Startup);
        var auto = new MenuItem { Header = "Start at Windows sign-in", IsCheckable = true, IsChecked = key?.GetValue("JarvisDEX") != null };
        auto.Click += (_, _) => { try { using var reg = Registry.CurrentUser.CreateSubKey(Startup); if (auto.IsChecked) reg.SetValue("JarvisDEX", "\"" + Environment.ProcessPath + "\" --tray"); else reg.DeleteValue("JarvisDEX", false); } catch (Exception ex) { Say(ex.Message); } };
        menu.Items.Add(auto); AddAwakeOption(menu); AddSoundOption(menu); AddUpdateOption(menu); Choice(menu, "Choose wallpaper…", () => Wallpaper(null, null)); Choice(menu, "Restore dusk wallpaper", () => ResetWall(null, null)); Choice(menu, "Toggle full screen    F11", () => Full(null, null)); Choice(menu, "Refresh apps and icons", () => Reload(null, null));
        var help = new MenuItem { Header = "Open quick guide" }; help.Click += (_, _) => Process.Start(new ProcessStartInfo("notepad.exe") { ArgumentList = { Path.Combine(root, "Guide.txt") }, UseShellExecute = false }); menu.Items.Add(help);
        var quit = new MenuItem { Header = "Exit JarvisDEX" }; quit.Click += (_, _) => Quit(); menu.Items.Add(quit);
        menu.PlacementTarget = Options; menu.IsOpen = true;
    }
}
