using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Buffers.Binary;
using System.Threading;
using System.Threading.Tasks;
using QRCoder;

public partial class PanelWindow
{
    WifiWindow wifi;
    public void OpenWifi(object sender, RoutedEventArgs args)
    {
        if (wireless && !settingUp) ShowPanel(); else ChooseWifi();
    }
}
public partial class WifiWindow : Window
{
    const int Limit = 16 * 1024 * 1024;
    readonly TextBlock info = new(), guide = new(), counter = new();
    readonly TextBox address = new();
    readonly CheckBox remember = new() { Content = "Remember phone address on this PC", Foreground = Brushes.White, Margin = new Thickness(0, 12, 0, 0) };
    readonly string savedAddress = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JarvisDEX", "wifi-address.txt");
    readonly Button connect = new(), send = new(), save = new(), disconnect = new(), refresh = new();
    readonly Image preview = new(), qr = new();
    readonly StackPanel pairing = new();
    readonly Grid content = new();
    readonly SemaphoreSlim writer = new(1, 1);
    TcpClient client;
    SslStream stream;
    X509Certificate2 cert;
    byte[] secret, pending, sample;
    DateTime until;
    string pendingName;
    int frames, generation;
    bool linked, closed;
    static Brush Paint(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
    public Action StateUpdate;
    public bool Paired => linked;
    public bool Pending => pending != null;
    public void BeginSession() => Reset("Ready to pair");
    public void PickSend() { if (linked && send.IsEnabled) SendFile(null, null); else info.Text = "Pair your phone before sending files."; }
    public void PickSave() { if (pending != null) SaveFile(null, null); else info.Text = "Inbox is empty. Choose Send a file on Android."; }
    public void Snapshot()
    {
        if (preview.Source is not BitmapSource image) { info.Text = "Start screen sharing on your phone to save a snapshot."; return; }
        var d = new Microsoft.Win32.SaveFileDialog { Filter = "PNG image|*.png", FileName = "JarvisDEX-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".png" };
        if (d.ShowDialog() != true) return;
        try { var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(image)); using var file = File.Create(d.FileName); png.Save(file); info.Text = "Snapshot saved."; } catch (Exception ex) { info.Text = ex.Message; }
    }
    public WifiWindow()
    {
        Title = "Wi-Fi Share  |  JarvisDEX"; Width = 680; Height = Math.Min(820, SystemParameters.WorkArea.Height - 16); MinWidth = 560; MinHeight = 490;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; Background = Paint("#121626"); Foreground = Brushes.White;
        var layout = new DockPanel { Margin = new Thickness(18, 2, 18, 12) };
        Content = layout;
        var head = new StackPanel(); DockPanel.SetDock(head, System.Windows.Controls.Dock.Top); layout.Children.Add(head);
        head.Children.Add(new TextBlock { Text = "Phone link", FontSize = 18, FontWeight = FontWeights.SemiBold });
        info.FontSize = 15; info.Foreground = Paint("#96F4D3"); info.TextWrapping = TextWrapping.Wrap; info.Margin = new Thickness(0, 6, 0, 12); head.Children.Add(info);
        var bottom = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; DockPanel.SetDock(bottom, System.Windows.Controls.Dock.Bottom); layout.Children.Add(bottom);
        void ButtonStyle(Button b, string label, Panel panel, RoutedEventHandler act)
        {
            b.Content = label; b.Padding = new Thickness(15, 10, 15, 10); b.Margin = new Thickness(0, 4, 8, 0); b.FontSize = 14; b.Background = Paint("#BAB6FF"); b.Foreground = Paint("#131929"); b.BorderThickness = new Thickness(0); b.Click += act; panel.Children.Add(b);
        }
        ButtonStyle(send, "Send file", bottom, SendFile); ButtonStyle(save, "Save received file", bottom, SaveFile); ButtonStyle(disconnect, "Disconnect", bottom, (_, _) => Reset("Session ended"));
        counter.VerticalAlignment = VerticalAlignment.Center; counter.Foreground = Paint("#BBC6E1"); bottom.Children.Add(counter);
        layout.Children.Add(content); content.Children.Add(preview); preview.Stretch = Stretch.Uniform;
        var scroll = new ScrollViewer { Content = pairing, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }; content.Children.Add(scroll);
        guide.Text = "1   On the same network, open JarvisDEX on Android and scan this code.\n2   Enter the phone’s Wi-Fi address below, then click Connect.";
        guide.TextWrapping = TextWrapping.Wrap; guide.FontSize = 15; guide.LineHeight = 24; pairing.Children.Add(guide);
        qr.Width = qr.Height = Math.Max(190, Math.Min(275, SystemParameters.WorkArea.Height - 540)); qr.Margin = new Thickness(0, 14, 0, 16); RenderOptions.SetBitmapScalingMode(qr, BitmapScalingMode.NearestNeighbor); pairing.Children.Add(qr);
        pairing.Children.Add(new TextBlock { Text = "Phone IPv4 address", FontSize = 14, Foreground = Paint("#D9DEFA") });
        var row = new WrapPanel(); pairing.Children.Add(row);
        address.MaxLength = 15; address.FontSize = 17; address.Padding = new Thickness(9, 6, 9, 6); address.Width = 210; address.Margin = new Thickness(0, 4, 10, 0);
        address.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter && connect.IsEnabled) Connect(null, null); };
        row.Children.Add(address); ButtonStyle(connect, "Connect", row, Connect); ButtonStyle(refresh, "New QR code", row, (_, _) => Reset("Scan the new code"));
        pairing.Children.Add(remember);
        if (File.Exists(savedAddress)) try { address.Text = File.ReadAllText(savedAddress); remember.IsChecked = true; } catch (IOException) { }
        remember.Unchecked += (_, _) => { try { File.Delete(savedAddress); } catch (IOException) { } };
        pairing.Children.Add(new TextBlock { Text = "Use a trusted network. The code expires after two minutes. Your phone controls what is shared. Screen sharing is view-only, with no sound.", TextWrapping = TextWrapping.Wrap, Foreground = Paint("#BFC4DE"), FontSize = 14, LineHeight = 21, Margin = new Thickness(0, 16, 0, 0) });
        Closed += (_, _) => { closed = true; generation++; client?.Dispose(); cert?.Dispose(); };

    }
    static string Url64(byte[] b) => Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_').TrimEnd('=');
    static BitmapImage Bitmap(byte[] b)
    {
        using var m = new MemoryStream(b); var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = m; i.EndInit(); i.Freeze(); return i;
    }
    void Reset(string status)
    {
        generation++; client?.Dispose(); stream = null; cert?.Dispose(); linked = false; ClearCatalog();
        pairing.Visibility = Visibility.Visible; preview.Source = null; StreamChanged?.Invoke(null); info.Text = status; frames = 0; counter.Text = "";
        send.Visibility = disconnect.Visibility = Visibility.Collapsed; save.Visibility = pending == null ? Visibility.Collapsed : Visibility.Visible;
        refresh.IsEnabled = connect.IsEnabled = true;
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var req = new CertificateRequest("CN=JarvisDEX", key, HashAlgorithmName.SHA256);
        using var temp = req.CreateSelfSigned(DateTimeOffset.UtcNow.AddHours(-1), DateTimeOffset.UtcNow.AddHours(1));
        cert = new X509Certificate2(temp.Export(X509ContentType.Pfx), (string)null, X509KeyStorageFlags.DefaultKeySet);
        secret = RandomNumberGenerator.GetBytes(32);
        using var gen = new QRCodeGenerator();
        using var code = gen.CreateQrCode("JD2:" + Url64(SHA256.HashData(cert.RawData)) + ":" + Url64(secret), QRCodeGenerator.ECCLevel.M);
        using var png = new PngByteQRCode(code); qr.Source = Bitmap(png.GetGraphic(9));
        until = DateTime.UtcNow.AddMinutes(2); Expire(generation); StateUpdate?.Invoke();
    }
    async void Expire(int id) { await Task.Delay(120000); if (id == generation && !linked && !closed) Reset("Code expired. Please scan this new one."); }
    static bool Local(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false; var b = ip.GetAddressBytes();
        return b[0] == 10 || (b[0] == 192 && b[1] == 168) || (b[0] == 172 && b[1] >= 16 && b[1] < 32);
    }
    async void Connect(object sender, RoutedEventArgs e)
    {
        if (!connect.IsEnabled || linked) return;
        if (DateTime.UtcNow >= until) { Reset("Please scan this fresh code."); return; }
        if (!IPAddress.TryParse(address.Text.Trim(), out var ip) || !Local(ip)) { info.Text = "Enter a private IPv4 address as shown on your phone."; return; }
        connect.IsEnabled = refresh.IsEnabled = false; var id = generation; info.Text = "Connecting over Wi-Fi…";
        try
        {
            client = new TcpClient { NoDelay = true };
            using var limit = new CancellationTokenSource(10000);
            await client.ConnectAsync(ip, 39827, limit.Token);
            var s = new SslStream(client.GetStream(), false);
            // Windows owns the QR-pinned certificate even though it initiated TCP.
            await s.AuthenticateAsServerAsync(new SslServerAuthenticationOptions { ServerCertificate = cert }, limit.Token);
            byte[] proof = new byte[32]; await s.ReadExactlyAsync(proof, limit.Token);
            if (id != generation || !CryptographicOperations.FixedTimeEquals(proof, secret)) throw new IOException();
            await s.WriteAsync(new byte[] { 1 }, limit.Token);
            if (closed || id != generation) return;
            if (remember.IsChecked == true) try { File.WriteAllText(savedAddress, ip.ToString()); } catch (IOException) { }
            stream = s; linked = true; StateUpdate?.Invoke(); qr.Source = null; pairing.Visibility = Visibility.Collapsed;
            send.Visibility = disconnect.Visibility = Visibility.Visible;
            info.Text = "Paired over Wi-Fi. Tap Share screen on Android or send a file.";
            counter.Text = "Connected"; Heartbeat(id); sample = RandomNumberGenerator.GetBytes(65536); await Write(5, sample); await Receive(s, id);
        }
        catch (Exception ex)
        {
            if (closed || id != generation) return;
            Diagnostic(ex.GetBaseException().Message); if (linked) Reset("Session ended. Scan the new code to reconnect.");
            else { client?.Dispose(); info.Text = "Check the phone address and QR code. " + ex.GetBaseException().Message; connect.IsEnabled = refresh.IsEnabled = true; }
        }
    }
    async void Heartbeat(int id)
    {
        while (linked && id == generation)
        {
            await Task.Delay(8000); if (!linked || id != generation) return;
            try { await Write(0, Array.Empty<byte>()); } catch { if (id == generation) Reset("Disconnected"); return; }
        }
    }
    async Task Write(byte type, byte[] b)
    {
        var s = stream ?? throw new IOException(); await writer.WaitAsync();
        try
        {
            using var timeout = new CancellationTokenSource(30000);
            byte[] h = new byte[5]; h[0] = type; BinaryPrimitives.WriteInt32BigEndian(h.AsSpan(1), b.Length);
            await s.WriteAsync(h, timeout.Token); if (b.Length > 0) await s.WriteAsync(b, timeout.Token);
        }
        finally { writer.Release(); }
    }
    async Task Receive(SslStream s, int id)
    {
        var h = new byte[5];
        while (id == generation)
        {
            using var timeout = new CancellationTokenSource(40000);
            await s.ReadExactlyAsync(h, timeout.Token); int size = BinaryPrimitives.ReadInt32BigEndian(h.AsSpan(1));
            if (size < 0 || size > Limit + 512) throw new IOException();
            byte[] b = new byte[size]; await s.ReadExactlyAsync(b, timeout.Token); if (id != generation) return;
            switch (h[0])
            {
                case 0: break;
                case 6: StartCatalog();break;
                case 7: AddIcon(b);break;
                case 8: EndCatalog();break;
                case 10:
                    if(size!=1)throw new IOException();
                    Diagnostic(b[0]==1?"Launch confirmed":"Launch unavailable");
                    Feedback?.Invoke(b[0]==1?"Opened on phone":"Bring JarvisDEX to the front on your phone and try again.");
                    break;
                case 11: ClearCatalog();info.Text="App sharing stopped.";break;
                case 5: if (!b.SequenceEqual(sample)) throw new IOException("Transfer check failed."); info.Text = "Paired  •  Transfer check passed. Tap Share app icons on your phone for the desktop."; System.Diagnostics.Trace.WriteLine("Transfer OK"); Diagnostic("Transfer check passed"); break;
                case 1:
                    var frame = await Task.Run(() => Bitmap(b)); if (id != generation) return;
                    preview.Source = frame; StreamChanged?.Invoke(frame); frames++; if (frames == 1) info.Text = "Live screen  •  View only";
                    if (frames % 10 == 1) counter.Text = frames + " frames"; if (frames == 1 || frames == 20) Diagnostic("Screen stream received " + frames + " frames"); break;
                case 2:
                    if (pending != null) { await Write(3, Encoding.UTF8.GetBytes("Save the previous file on Windows first.")); break; }
                    if (size < 3) throw new IOException();
                    int n = BinaryPrimitives.ReadUInt16BigEndian(b); if (n > 510 || n + 2 > size || n == 0) throw new IOException();
                    var title = Encoding.UTF8.GetString(b, 2, n);
                    pendingName = new string(title.Select(c => Path.GetInvalidFileNameChars().Contains(c) || char.IsControl(c) ? '_' : c).ToArray());
                    pending = b[(2 + n)..]; StateUpdate?.Invoke(); save.Visibility = Visibility.Visible; info.Text = "File received  •  " + pendingName; break;
                case 3: info.Text = Encoding.UTF8.GetString(b); break;
                case 4: preview.Source = null; StreamChanged?.Invoke(null); frames = 0; counter.Text = "Connected"; info.Text = "Screen sharing stopped."; break;
                default: throw new IOException();
            }
        }
    }
    static void Diagnostic(string line) { if (Environment.GetEnvironmentVariable("JARVISDEX_TEST") == "1") try { File.AppendAllText(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JarvisDEX", "wifi-test.log"), DateTime.Now.ToString("T") + " " + line + Environment.NewLine); } catch { } }
    async void SendFile(object sender, RoutedEventArgs e)
    {
        int id = generation;
        var d = new Microsoft.Win32.OpenFileDialog { Title = "Send to paired phone (16 MiB maximum)" };
        if (d.ShowDialog() != true || id != generation) return;
        try
        {
            send.IsEnabled = false;
            var title = Encoding.UTF8.GetBytes(Path.GetFileName(d.FileName)); long size = new FileInfo(d.FileName).Length;
            if (size > Limit || title.Length > 510) { info.Text = "Select a file up to 16 MiB with a shorter name."; return; }
            byte[] b = new byte[2 + title.Length + size]; BinaryPrimitives.WriteUInt16BigEndian(b, (ushort)title.Length); title.CopyTo(b, 2);
            using var file = File.OpenRead(d.FileName); await file.ReadExactlyAsync(b.AsMemory(2 + title.Length)); if (id != generation) return;
            info.Text = "Sending file…"; await Write(2, b);
        }
        catch (Exception ex) { info.Text = ex.Message; }
        finally { send.IsEnabled = true; }
    }
    async void SaveFile(object sender, RoutedEventArgs e)
    {
        if (pending == null) return; var d = new Microsoft.Win32.SaveFileDialog { Title = "Save from phone", FileName = pendingName, OverwritePrompt = true };
        if (d.ShowDialog() != true) return;
        try { await File.WriteAllBytesAsync(d.FileName, pending); pending = null; StateUpdate?.Invoke(); save.Visibility = Visibility.Collapsed; info.Text = "File saved."; } catch (Exception ex) { info.Text = ex.Message; }
    }
}
