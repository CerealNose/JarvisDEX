using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

public partial class PanelWindow
{
    // One control-only session owns scrcpy's restore-on-exit setting across all app windows.
    readonly string awakeFile = Path.Combine(prefs, "keep-awake.usb");
    Process keeper;
    bool keepAwake, workstationLocked;
    DateTime retryAfter;
    void InitAwake()
    {
        keepAwake = File.Exists(awakeFile);
        SystemEvents.SessionSwitch += OnSessionSwitch;
        IsVisibleChanged += (_, _) => SyncAwake();
        Closed += (_, _) => { SystemEvents.SessionSwitch -= OnSessionSwitch; StopAwake(); };
    }
    void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        Dispatcher.InvokeAsync(() => {
            if (e.Reason == SessionSwitchReason.SessionLock || e.Reason == SessionSwitchReason.RemoteDisconnect ||
                e.Reason == SessionSwitchReason.ConsoleDisconnect) workstationLocked = true;
            else if (e.Reason == SessionSwitchReason.SessionUnlock) workstationLocked = false;
            SyncAwake();
        });
    }
    void AddAwakeOption(ContextMenu menu)
    {
        var item = new MenuItem { Header = "Keep phone awake over USB", IsCheckable = true, IsChecked = keepAwake };
        item.Click += (_, _) => {
            try {
                if (item.IsChecked) File.WriteAllText(awakeFile,"on"); else File.Delete(awakeFile);
                keepAwake = item.IsChecked;
                retryAfter = DateTime.MinValue;
                SyncAwake();
                Say(keepAwake ? "Keep awake enabled. Unlock once if needed. Lock the phone manually before leaving." : "Keep awake disabled.");
            } catch (Exception ex) { item.IsChecked = keepAwake; Say(ex.Message); }
        };
        menu.Items.Add(item);
    }
    void StopAwake()
    {
        var p = keeper;
        if (p == null) return;
        try {
            if (!p.HasExited) p.Kill();
            keeper = null;
            p.Dispose();
            retryAfter = DateTime.UtcNow.AddSeconds(2);
        } catch (Exception ex) { Say("Could not stop keep awake. Disconnect USB. " + ex.Message); }
    }
    void SyncAwake()
    {
        if (!keepAwake || exit || !ready || settingUp || workstationLocked || (!IsVisible && sessions.Count == 0)) {
            StopAwake(); return;
        }
        if (keeper != null) {
            if (!keeper.HasExited) return;
            keeper.Dispose(); keeper = null;
            retryAfter = DateTime.UtcNow.AddSeconds(10);
            Say("Keep awake stopped. Check the USB connection.");
        }
        if (DateTime.UtcNow < retryAfter) return;
        try {
            keeper = Process.Start(StartInfo("scrcpy", "-s", Device, "--no-window", "--no-video", "--no-audio",
                "--no-power-on", "--no-clipboard-autosync", "--stay-awake"));
            keeper.BeginOutputReadLine(); keeper.BeginErrorReadLine();
        } catch (Exception ex) {
            retryAfter = DateTime.UtcNow.AddSeconds(30);
            Say("Keep awake unavailable. " + ex.Message);
        }
    }
}
