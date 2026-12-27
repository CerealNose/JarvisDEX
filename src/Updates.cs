using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

public partial class PanelWindow
{
    const string Releases = "https://github.com/CerealNose/JarvisDEX/releases";
    readonly string updatesOff = Path.Combine(prefs, "no-update-check");
    DateTime nextUpdateCheck = DateTime.UtcNow.AddSeconds(10);
    string updateTag;
    static Version Installed { get { var v = typeof(PanelWindow).Assembly.GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }
    // Only a plain vX.Y.Z tag from our own releases page counts, so nothing else can reach the browser.
    static string NewerTag(string location, Version installed)
    {
        var m = Regex.Match(location ?? "", @"\A" + Regex.Escape(Releases) + @"/tag/(v(\d{1,4}\.\d{1,4}\.\d{1,4}))\z");
        return m.Success && Version.Parse(m.Groups[2].Value) > installed ? m.Groups[1].Value : null;
    }
    async Task CheckUpdates()
    {
        if (DateTime.UtcNow < nextUpdateCheck || File.Exists(updatesOff)) return;
        nextUpdateCheck = DateTime.UtcNow.AddHours(24);
        try
        {
            using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("JarvisDEX");
            using var response = await client.GetAsync(Releases + "/latest", HttpCompletionOption.ResponseHeadersRead);
            string tag = NewerTag(response.Headers.Location?.ToString(), Installed);
            if (tag == null || File.Exists(updatesOff)) return;
            updateTag = tag; Update.Content = "Update " + tag[1..]; Update.Visibility = Visibility.Visible;
        }
        catch { nextUpdateCheck = DateTime.UtcNow.AddHours(1); }
    }
    void OpenUpdate(object sender, RoutedEventArgs e)
    {
        if (updateTag != null) Process.Start(new ProcessStartInfo(Releases + "/tag/" + updateTag) { UseShellExecute = true })?.Dispose();
    }
    void AddUpdateOption(ContextMenu menu)
    {
        var item = new MenuItem { Header = "Check for updates", IsCheckable = true, IsChecked = !File.Exists(updatesOff) };
        item.Click += (_, _) => {
            try {
                if (item.IsChecked) { File.Delete(updatesOff); nextUpdateCheck = DateTime.UtcNow; }
                else { File.WriteAllText(updatesOff, "off"); updateTag = null; Update.Visibility = Visibility.Collapsed; }
            } catch (Exception ex) { Say(ex.Message); }
        };
        menu.Items.Add(item);
    }
}
