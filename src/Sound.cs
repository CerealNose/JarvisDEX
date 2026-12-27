using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows.Controls;

public partial class PanelWindow
{
    // scrcpy captures the phone's whole audio output, so one shared session avoids an echo between app windows.
    readonly string soundFile = Path.Combine(prefs, "pc-sound.on");
    Process speaker;
    bool pcSound;
    int soundFailures;
    DateTime soundStarted, soundRetry;
    void InitSound()
    {
        pcSound = File.Exists(soundFile);
        Closed += (_, _) => StopSound();
    }
    void AddSoundOption(ContextMenu menu)
    {
        var item = new MenuItem { Header = "Play phone sound on this PC", IsCheckable = true, IsChecked = pcSound };
        item.Click += (_, _) => {
            try {
                if (item.IsChecked) File.WriteAllText(soundFile, "on"); else File.Delete(soundFile);
                pcSound = item.IsChecked; soundFailures = 0; soundRetry = DateTime.MinValue;
                SyncSound();
                Say(pcSound ? "Phone sound plays on this PC while an app window is open." : "Phone sound stays on the phone.");
            } catch (Exception ex) { item.IsChecked = pcSound; Say(ex.Message); }
        };
        menu.Items.Add(item);
    }
    // Wait for a visible window: two scrcpy sessions starting together can remove each other's server file.
    bool AppWindowOpen() => sessions.Values.Any(p => { try { p.Refresh(); return !p.HasExited && p.MainWindowHandle != IntPtr.Zero; } catch { return false; } });
    void StopSound()
    {
        var p = speaker; if (p == null) return;
        try { if (!p.HasExited) p.Kill(); } catch { }
        speaker = null; p.Dispose();
    }
    void SyncSound()
    {
        if (sessions.Count == 0) soundFailures = 0;
        if (!pcSound || exit || !ready || settingUp || sessions.Count == 0) { StopSound(); return; }
        if (speaker != null)
        {
            if (!speaker.HasExited) return;
            speaker.Dispose(); speaker = null;
            soundFailures = DateTime.UtcNow - soundStarted < TimeSpan.FromSeconds(15) ? soundFailures + 1 : 1;
            soundRetry = DateTime.UtcNow.AddSeconds(5);
            if (soundFailures >= 3) Say("Phone sound is unavailable. It needs Android 11 or later, and the phone unlocked.");
        }
        if (soundFailures >= 3 || DateTime.UtcNow < soundRetry || !AppWindowOpen()) return;
        try
        {
            speaker = Process.Start(StartInfo("scrcpy", "-s", Device, "--no-window", "--no-video", "--no-control", "--require-audio"));
            soundStarted = DateTime.UtcNow;
            speaker.BeginOutputReadLine(); speaker.BeginErrorReadLine();
        }
        catch (Exception ex) { soundFailures = 3; Say("Phone sound is unavailable. " + ex.Message); }
    }
}
