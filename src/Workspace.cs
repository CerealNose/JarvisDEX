using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

public partial class PanelWindow
{
    bool wireless, expanded;
    string modePath = Path.Combine(prefs, "connection.txt");
    void ChooseWifi()
    {
        if (transfer || installing || sessions.Count > 0 || refreshing) { Say("Finish transfers and close Android app windows first."); return; }
        EndSetup();
        File.WriteAllText(modePath, "wifi");
        wireless = true; ready = false; epoch++; apps.Clear(); icons.Clear(); downloads.Clear();
        ConfigureMode(); Draw(); ShowPanel();
    }
    void ConfigureMode()
    {
        var usb = wireless ? Visibility.Collapsed : Visibility.Visible;
        Pins.Visibility = Files.Visibility = Mirror.Visibility = Quality.Visibility = UsbRefresh.Visibility = usb;
        All.Content = wireless && !PhoneApps ? "Wi-Fi tools" : "All apps";
        if(PhoneApps){ Pins.Visibility=Files.Visibility=Visibility.Visible;Files.Content="Wi-Fi tools"; }else Files.Content="Downloads";
        Send.Content = wireless ? "Send file" : "Send files";
        Folder.ToolTip = wireless ? "Save incoming file" : "Downloads";
        if (!wireless) { FrameBox.Visibility = Visibility.Collapsed; Model.Text = "Android"; Status.Text = "Checking USB"; return; }
        Model.Text = PhoneApps?"Android":"Wi-Fi Share"; Status.Text = wifi?.Paired == true ? "Wi-Fi connected" : "Ready to pair";
        tray.Text = "JarvisDEX • " + Status.Text; Send.IsEnabled = wifi?.Paired == true;
    }
    void ShowPanel()
    {
        HideStart();
        if (wifi == null)
        {
            wifi = new WifiWindow();
            wifi.CatalogChanged=SetPhoneApps;
            wifi.Feedback=message=>{if(message=="Opened on phone"&&wifi?.ShowingScreen==true)ShowPanel();else Say(message);};
            wifi.StateUpdate = () => { if (wireless) { ConfigureMode(); Draw(); } };
            var inner = wifi.Content; wifi.Content = null; WifiBody.Content = inner;
            wifi.BeginSession();
        }
        FrameBox.Visibility = Visibility.Visible; ArrangePanel();
    }
    void ArrangePanel()
    {
        if (!wireless) return;
        double areaW = Math.Max(780, ActualWidth - 24), areaH = Math.Max(430, ActualHeight - 118);
        FrameBox.Width = expanded ? areaW : Math.Min(areaW - 150, 630);
        FrameBox.Height = expanded ? areaH : Math.Min(areaH, 718);
        FrameBox.HorizontalAlignment = HorizontalAlignment.Center;
        FrameBox.Margin = expanded ? new Thickness(0) : new Thickness(110, 0, 0, 0);
        FrameBox.RenderTransform = Transform.Identity;
    }
    void ExpandPanel(object sender, RoutedEventArgs args) { expanded = !expanded; ArrangePanel(); }
    void HidePanel(object sender, RoutedEventArgs args) { FrameBox.Visibility = Visibility.Collapsed; }
    void EndPanel(object sender, RoutedEventArgs args)
    {
        if (wifi?.Pending == true && MessageBox.Show(this, "Discard the unsaved incoming file?", "Close Wi-Fi Share", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        if(wifi!=null){wifi.CatalogChanged=null;wifi.Feedback=null;wifi.StateUpdate=null;wifi.Close();} wifi = null; SetPhoneApps(null,null); WifiBody.Content = null; FrameBox.Visibility = Visibility.Collapsed;
        if (wireless) { ConfigureMode(); Draw(); }
    }
    void MovePanel(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
    {
        if (expanded) return;
        var current = FrameBox.RenderTransform as TranslateTransform;
        double dx = Math.Max(0, (ActualWidth - FrameBox.ActualWidth - 24) / 2), dy = Math.Max(0, (ActualHeight - FrameBox.ActualHeight - 112) / 2);
        FrameBox.RenderTransform = new TranslateTransform(Math.Clamp((current?.X ?? 0) + e.HorizontalChange, -dx - 54, dx - 54), Math.Clamp((current?.Y ?? 0) + e.VerticalChange, -dy, dy));
    }
    void Tools(Panel target, int kind, string filter = "")
    {
        void Add(string name, string glyph, string color, Action action)
        {
            if (!name.Contains(filter, StringComparison.OrdinalIgnoreCase)) return;
            var stack = new StackPanel();
            int size = kind == 2 ? 32 : 48;
            stack.Children.Add(new Border { CornerRadius = new CornerRadius(size * .3), Background = ColorOf(color), Width = size, Height = size, Child = new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), Text = glyph, FontSize = size * .54, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Foreground = ColorOf("#16192D") } });
            if (kind != 2)
            {
                var text = new TextBlock { Text = name, FontSize = 13, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Width = 90 };
                if (kind == 0) text.Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 5, ShadowDepth = 1 };
                stack.Children.Add(text);
            }
            var item = Tile(name, stack, name); item.Width = kind == 2 ? 50 : 96; item.Height = kind == 2 ? 48 : 94;
            item.Click += (_, _) => { HideStart(); action(); }; target.Children.Add(item);
        }
        Add(wifi?.Paired == true ? "Phone screen" : "Pair phone", "\uE8EA", "#B9B3FF", ShowPanel);
        Add("Send file", "\uE898", "#94EDD1", () => { ShowPanel(); wifi.PickSend(); });
        Add(wifi?.Pending == true ? "Save new file" : "Inbox", "\uE896", "#FFCCA4", () => { ShowPanel(); wifi.PickSave(); });
        Add("Snapshot", "\uE722", "#9FD7FF", () => { ShowPanel(); wifi.Snapshot(); });
        if (kind == 2) return;
        Add("Wallpaper", "\uE91B", "#E2B5F9", () => Wallpaper(null, null));
        Add("Full screen", "\uE740", "#B2C3FF", () => Full(null, null));
        Add("Quick guide", "\uE82D", "#F7D999", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("notepad.exe") { ArgumentList = { Path.Combine(root, "Guide.txt") }, UseShellExecute = false }));
        Add("Settings", "\uE713", "#ADC0D8", () => Prefs(null, null));
    }
}
