using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

public partial class PanelWindow
{
    CancellationTokenSource transferCancel;
    static string Quote(string path) => "'" + path.Replace("'", "'\\''") + "'";
    static string Size(long bytes) => bytes >= 1L << 30 ? (bytes / (double)(1L << 30)).ToString("0.0") + " GB" : bytes >= 1L << 20 ? (bytes / (double)(1L << 20)).ToString("0") + " MB" : Math.Max(1, bytes >> 10) + " KB";
    static async Task<long> PhoneSize(string path)
    {
        try { return long.TryParse((await Run(6, "adb", "-s", Device, "shell", "stat -c %s " + Quote(path))).Trim(), out long n) ? n : 0; } catch { return 0; }
    }
    void BeginTransfer()
    {
        transfer = true; transferCancel = new CancellationTokenSource();
        CancelCopy.IsEnabled = true; CancelCopy.Visibility = Visibility.Visible;
        CopyBar.IsIndeterminate = true; CopyBar.Visibility = Visibility.Visible;
    }
    void EndTransfer()
    {
        transfer = false; transferCancel?.Dispose(); transferCancel = null;
        CopyBar.IsIndeterminate = false; CopyBar.Value = 0;
        CopyBar.Visibility = CancelCopy.Visibility = Visibility.Collapsed;
    }
    void CancelTransfer(object sender, RoutedEventArgs e) { CancelCopy.IsEnabled = false; transferCancel?.Cancel(); }
    void ShowProgress(string label, long copied, long total)
    {
        if (copied <= 0 || total <= 0) { Say(label + "…"); return; }
        double percent = Math.Min(100, copied * 100.0 / total);
        CopyBar.IsIndeterminate = false; CopyBar.Value = percent;
        Say(label + "  •  " + (int)percent + "%  •  " + Size(Math.Min(copied, total)) + " of " + Size(total));
    }
    // adb only prints progress in a terminal, so watch the size of the file being written instead.
    // There is no time limit: adb reports an error itself if the phone disconnects.
    async Task CopyFile(string label, long total, Func<Task<long>> copied, params string[] args)
    {
        var token = transferCancel.Token; token.ThrowIfCancellationRequested();
        ShowProgress(label, 0, total);
        using var p = Process.Start(StartInfo("adb", new[] { "-s", Device }.Concat(args).ToArray()));
        using var stop = token.Register(() => { try { p.Kill(); } catch { } });
        var stdout = p.StandardOutput.ReadToEndAsync(); var stderr = p.StandardError.ReadToEndAsync();
        var done = p.WaitForExitAsync();
        while (await Task.WhenAny(done, Task.Delay(700)) != done)
        {
            long n = await copied();
            if (!done.IsCompleted) ShowProgress(label, n, total);
        }
        await done; string text = (await stderr + "\n" + await stdout).Trim();
        token.ThrowIfCancellationRequested();
        if (p.ExitCode != 0) throw new Exception(text.Split('\n').LastOrDefault() ?? "USB command failed.");
    }
}
