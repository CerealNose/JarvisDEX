using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows.Media.Effects;

public partial class PanelWindow
{
    Dictionary<string, BitmapImage> icons = new();
    string wallSetting = Path.Combine(prefs, "wallpaper.txt");
    DateTime toastUntil;
    WindowState previous;
    bool full;
    static BitmapImage Decode(byte[] bytes, int width)
    {
        var i = new BitmapImage(); using var stream = new MemoryStream(bytes);
        i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = stream; i.DecodePixelWidth = width; i.EndInit(); i.Freeze(); return i;
    }
    void LoadWall(string file) { Wall.Background = new ImageBrush(Decode(File.ReadAllBytes(file), 2880)) { Stretch = Stretch.UniformToFill }; }
    void Wallpaper(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog { Title = "Choose desktop wallpaper", Filter = "Image files|*.jpg;*.jpeg;*.png;*.bmp" };
        if (dlg.ShowDialog() != true) return;
        try { LoadWall(dlg.FileName); File.WriteAllText(wallSetting, dlg.FileName); HideStart(); } catch { Say("That picture could not be opened."); }
    }
    void ResetWall(object s, RoutedEventArgs e) { File.Delete(wallSetting); LoadWall(Path.Combine(root, "Dusk.jpg")); HideStart(); }
    void Full(object s, RoutedEventArgs e)
    {
        HideStart();
        if (!full) { previous = WindowState; WindowState = WindowState.Normal; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; WindowState = WindowState.Maximized; }
        else { WindowState = WindowState.Normal; WindowStyle = WindowStyle.SingleBorderWindow; ResizeMode = ResizeMode.CanResize; WindowState = previous; }
        full = !full;
    }
    void ClockTick()
    {
        var now = DateTime.Now;
        Clock.Text = BigClock.Text = now.ToString("HH:mm"); Day.Text = now.ToString("dd MMM"); DateLine.Text = now.ToString("dddd, d MMMM");
        if (now >= toastUntil && !transfer) Toast.Visibility = Visibility.Collapsed;
    }
    void SizePanel()
    {
        Launcher.Height = Math.Min(590, Math.Max(380, ActualHeight - 123));
        DesktopScroll.Width = wireless ? (PhoneApps?336:225) : ActualWidth >= 1300 ? 442 : 336; ArrangePanel();
    }
    void InitDesktop()
    {
        try { LoadWall(File.ReadAllText(wallSetting)); } catch { LoadWall(Path.Combine(root, "Dusk.jpg")); }
        ClockTick(); SizeChanged += (_, _) => SizePanel();
        TaskScroll.PreviewMouseWheel += (_, e) => { TaskScroll.ScrollToHorizontalOffset(TaskScroll.HorizontalOffset - Math.Sign(e.Delta) * 104); e.Handled = true; };
        PreviewKeyDown += (_, e) => { if (!settingUp && e.Key == Key.F11) { Full(null, null); e.Handled = true; } };
        Wall.MouseRightButtonDown += (_, _) => HideStart();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height - 20); Width = Math.Min(Width, SystemParameters.WorkArea.Width - 20);
    }
    void Say(string s) { Note.Text = s; Note.ToolTip = s; toastUntil = DateTime.Now.AddSeconds(5); Toast.Visibility = Visibility.Visible; }
    void HideStart() { Launcher.Visibility = Visibility.Collapsed; Start.Background = Brushes.Transparent; Keyboard.ClearFocus(); }
    void Dismiss(object sender, MouseButtonEventArgs e) => HideStart();
    void DesktopClick(object sender, MouseButtonEventArgs e) { if (Launcher.IsVisible) { HideStart(); e.Handled = true; } }
    void ToggleStart(object sender, RoutedEventArgs e) { if (Launcher.IsVisible) HideStart(); else Open(All); }
    void Find(object sender, RoutedEventArgs e) => Open(All);
    void OpenFiles(object sender, RoutedEventArgs e) { if (wireless) { ShowPanel(); wifi.PickSave(); } else Open(Files); }
    void Open(Button page)
    {
        Launcher.Visibility = Visibility.Visible; Start.Background = ColorOf("#36415E"); Tab(page, null); Query.Focus(); Query.SelectAll();
    }
    async void Tab(object sender, RoutedEventArgs e) { view = (Button)sender; Query.Clear(); MenuDraw(); if (view == Files && ready) await ReadFiles(); }
    void Search(object s, TextChangedEventArgs e) { if (view != null) MenuDraw(); }
    void LayoutCards()
    {
        double w = Scroll.ViewportWidth; if (w < 150) return;
        foreach (Button card in Cards.Children.OfType<Button>()) card.Width = Math.Floor(w / (view == Files && !wireless ? 2 : 6)) - .5;
    }
    async Task FetchIcons(int gen)
    {
        var tmp = "/data/local/tmp/jarvisdex-" + Guid.NewGuid().ToString("N") + ".jar";
        try
        {
            string packages = string.Join(" ", apps.Keys);
            if (packages.Length == 0) return;
            await Run(12, "adb", "-s", Device, "push", Path.Combine(root, "icons.jar"), tmp);
            var rows = await Run(40, "adb", "-s", Device, "shell", "chmod 400 " + tmp + " && CLASSPATH=" + tmp + " app_process /system/bin JarvisIcons " + packages);
            var map = await Task.Run(() =>
            {
                var data = new Dictionary<string, BitmapImage>();
                foreach (string row in rows.Split('\n'))
                {
                    int pos = row.IndexOf(' '); if (pos < 1) continue;
                    try { data[row[..pos]] = Decode(Convert.FromBase64String(row[(pos + 1)..]), 120); } catch { }
                }
                return data;
            });
            if (gen != epoch) return;
            icons = map; Draw(); Toast.Visibility = Visibility.Collapsed;
            if (map.Count == 0) Say("Could not read phone icons. Try Refresh.");
        }
        catch (Exception ex) { Say("Icons unavailable. " + ex.Message); }
        finally { try { await Run(6, "adb", "-s", Device, "shell", "rm", "-f", tmp); } catch { } }
    }
    UIElement IconFor(string k, int size)
    {
        if (icons.TryGetValue(k, out var icon))
        {
            var img = new Image { Source = icon, Height = size, Width = size, Stretch = Stretch.Uniform };
            RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality); return img;
        }
        return new Border { Width = size, Height = size, CornerRadius = new CornerRadius(size * .25), Background = ColorOf("#474E79"), Child = new TextBlock { Text = k == "mirror" ? "\uE8EA" : k == "download" ? "\uE896" : "\uE71D", FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = size * .52, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } };
    }
    static Button Tile(string label, UIElement inner, string tip)
    {
        var b = new Button { Content = inner, Padding = new Thickness(2), ToolTip = tip, Background = Brushes.Transparent };
        System.Windows.Automation.AutomationProperties.SetName(b, label); return b;
    }
    static void Choice(ContextMenu m, string label, Action act)
    {
        var item = new MenuItem { Header = label }; item.Click += (_, _) => act(); m.Items.Add(item);
    }
    void SavePins() { File.WriteAllLines(PhoneApps?wifiPinsPath:pinfile, pins); Draw(); }
    void TileMenu(Button tile, string k)
    {
        var m = new ContextMenu(); bool pinned = pins.Contains(k);
        Choice(m, pinned ? "Remove from desktop" : "Add to desktop", () => { if (!pins.Remove(k)) pins.Add(k); SavePins(); });
        if (pinned) Choice(m, "Move to first position", () => { pins.Remove(k); pins.Insert(0, k); SavePins(); });
        if (panes.ContainsKey(k)) Choice(m,"Close view",()=>ClosePane(k));
        if (sessions.ContainsKey(k)) Choice(m, "Close window", () => CloseApp(k));
        tile.ContextMenu = m;
    }
    Button Shortcut(string k, bool desktop)
    {
        var title = apps[k]; var stack = new StackPanel();
        var t = new TextBlock { Text = title, Foreground = Brushes.White, FontSize = desktop ? 13 : 12, FontWeight = desktop ? FontWeights.SemiBold : FontWeights.Normal, Width = desktop ? 100 : 90, Height = 38, LineHeight = 17, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0) };
        var icon = IconFor(k, desktop ? 52 : 42);
        if (desktop)
        {
            t.Effect = new DropShadowEffect { BlurRadius = 5, ShadowDepth = 1, Opacity = 1 };
            ((FrameworkElement)icon).Effect = new DropShadowEffect { BlurRadius = 8, ShadowDepth = 2, Opacity = .37 };
        }
        stack.Children.Add(icon); stack.Children.Add(t);
        var b = Tile(title, stack, title + "\n" + k); b.Width = desktop ? 104 : 96; b.Height = desktop ? 104 : 94;
        b.Click += (_, _) => Launch(k, title); TileMenu(b, k);
        if (desktop)
        {
            Point start = default;
            b.PreviewMouseLeftButtonDown += (_, e) => start = e.GetPosition(this);
            b.PreviewMouseMove += (_, e) => { if (e.LeftButton == MouseButtonState.Pressed && b.IsMouseCaptured && (e.GetPosition(this) - start).Length > 9) { b.ReleaseMouseCapture(); DragDrop.DoDragDrop(b, new DataObject("JarvisDEX.Shortcut", k), DragDropEffects.Move); } };
            b.AllowDrop = true; b.DragOver += (_, e) => { if (e.Data.GetDataPresent("JarvisDEX.Shortcut")) { e.Effects = DragDropEffects.Move; e.Handled = true; } };
            b.Drop += (_, e) => { if (e.Data.GetData("JarvisDEX.Shortcut") is string src && pins.Contains(src) && src != k) { int idx = pins.IndexOf(k); pins.Remove(src); pins.Insert(idx, src); SavePins(); e.Handled = true; } };
        }
        return b;
    }
    void CloseApp(string k) { if (sessions.TryGetValue(k, out var p)) try { p.CloseMainWindow(); } catch { } }
    void MinimizeApps(object sender, RoutedEventArgs e)
    {
        HideStart(); if (wireless) {FrameBox.Visibility = Visibility.Collapsed;foreach(var pane in panes.Values)pane.Box.Visibility=Visibility.Collapsed;} foreach (var p in sessions.Values) try { p.Refresh(); if (p.MainWindowHandle != IntPtr.Zero) ShowWindow(p.MainWindowHandle, 6); } catch { }
    }
    void Draw()
    {
        Shortcuts.Children.Clear(); Tasks.Children.Clear(); if (wireless && !PhoneApps) { DesktopScroll.Width = 225; Tools(Shortcuts, 0); Tools(Tasks, 2); MenuDraw(); return; }
        if(PhoneApps)DesktopScroll.Width=336;
        if ((!ready&&!PhoneApps) || apps.Count == 0)
        {
            Shortcuts.Children.Add(new TextBlock { Text = ready ? "Loading apps…" : "Connect your phone via USB", TextWrapping = TextWrapping.Wrap, FontSize = 15, Margin = new Thickness(8) });
        }
        else
        {
            foreach (var k in pins.Where(apps.ContainsKey)) Shortcuts.Children.Add(Shortcut(k, true));
            if (Shortcuts.Children.Count == 0) Shortcuts.Children.Add(new TextBlock { Text = "Right-click an app in Start to add it here.", TextWrapping = TextWrapping.Wrap });
            var running = PhoneApps ? panes.Keys.ToList() : sessions.Keys.ToList();
            var dock = pins.Where(apps.ContainsKey).Take(5).Concat(running).Distinct();
            foreach (var k in dock)
            {
                var name = k == "mirror" ? "Phone" : apps.GetValueOrDefault(k, k);
                var g = new StackPanel(); g.Children.Add(IconFor(k, 32)); g.Children.Add(new Border { Margin = new Thickness(0, 4, 0, 0), Width = 19, Height = 3, CornerRadius = new CornerRadius(2), Background = running.Contains(k) ? ColorOf("#A8F4E0") : Brushes.Transparent });
                var b = Tile(name, g, name); b.Width = 50; b.Height = 51; b.Padding = new Thickness(4, 7, 4, 3); b.Click += (_, _) => Launch(k, name);
                if (k != "mirror") TileMenu(b, k); else { var m = new ContextMenu(); Choice(m, "Close mirror", () => CloseApp(k)); b.ContextMenu = m; }
                Tasks.Children.Add(b);
            }
        }
        MenuDraw();
    }
    void MenuDraw()
    {
        if (view == null) return;
        foreach (var b in new[] { Pins, All, Files }) { b.Background = ColorOf(view == b ? "#404766" : "#171B2D"); b.Foreground = ColorOf(view == b ? "#FFFFFF" : "#B8BFD6"); }
        Hint.Text = view == Files ? "Search downloads" : "Search apps"; Hint.Visibility = Query.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden;
        Cards.Children.Clear(); if (!Launcher.IsVisible) return; Scroll.ScrollToTop();
        string q = Query.Text.Trim(); bool match(string s) => s.Contains(q, StringComparison.OrdinalIgnoreCase);
        if (wireless && (!PhoneApps||view==Files)) { Hint.Text = "Search Wi-Fi tools"; Tools(Cards, 1, q); Count.Text = Cards.Children.Count + (Cards.Children.Count == 1 ? " tool" : " tools"); LayoutCards(); return; }
        if (ready && view == Files)
        {
            foreach (var f in downloads.Where(match))
            {
                var row = new StackPanel { Orientation = Orientation.Horizontal }; row.Children.Add(IconFor("download", 26)); row.Children.Add(new TextBlock { Margin = new Thickness(9, 0, 0, 0), Text = f, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center, Width = 224, FontWeight = FontWeights.Normal });
                var b = Tile(f, row, "Save to PC • " + f); b.Height = 48; b.Click += async (_, _) => { HideStart(); await Receive(f); }; Cards.Children.Add(b);
            }
        }
        else if (ready||PhoneApps)
        {
            IEnumerable<string> keys = view == Pins ? pins.Where(apps.ContainsKey) : apps.Keys.OrderBy(k => apps[k], StringComparer.CurrentCultureIgnoreCase);
            foreach (var k in keys.Where(k => match(k) || match(apps[k])).OrderByDescending(k => apps[k].StartsWith(q, StringComparison.OrdinalIgnoreCase))) Cards.Children.Add(Shortcut(k, false));
        }
        int count = Cards.Children.Count; Count.Text = (ready||PhoneApps) ? count + (view == Files ? " file" : " app") + (count == 1 ? "" : "s") : "";
        if (count == 0) Cards.Children.Add(new TextBlock { Text = !ready&&!PhoneApps ? "Connect your phone by USB." : apps.Count == 0 ? "Loading…" : q != "" ? "No matches found." : view == Files ? "No files in Download." : "Right-click an app to add it to your desktop.", Foreground = ColorOf("#BFC7DE"), Margin = new Thickness(8, 20, 0, 0) });
        LayoutCards();
    }
}
