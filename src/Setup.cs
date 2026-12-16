// First-run setup: copies this exe to a fixed folder so "Start with Windows" never points at Downloads.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

static class Setup
{
    public static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DevicesBattery");
    public static readonly string Exe = Path.Combine(Dir, "DevicesBattery.exe");
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", RunName = "DevicesBattery";

    public static bool IsInstalledCopy(string exePath)
    {
        return string.Equals(Path.GetFullPath(exePath), Exe, StringComparison.OrdinalIgnoreCase);
    }

    static bool StartupOn()
    {
        using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue(RunName) != null;
    }

    // The installed copy may be running (it locks its exe): stop it before overwriting.
    static void StopInstalledCopy()
    {
        foreach (var p in Process.GetProcessesByName("DevicesBattery"))
            try
            {
                if (p.Id != Process.GetCurrentProcess().Id && string.Equals(p.MainModule.FileName, Exe, StringComparison.OrdinalIgnoreCase))
                { p.Kill(); p.WaitForExit(5000); }
            }
            catch (Exception) { }
    }

    static void Install(bool startup)
    {
        StopInstalledCopy();
        Directory.CreateDirectory(Dir);
        File.Copy(Application.ExecutablePath, Exe, true);
        using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
            if (startup) k.SetValue(RunName, "\"" + Exe + "\""); else k.DeleteValue(RunName, false);
        Process.Start(Exe);
    }

    public static void Run()
    {
        var f = new Form
        {
            Text = "Devices Battery setup", FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterScreen,
            MaximizeBox = false, MinimizeBox = false, ClientSize = new Size(420, 140), Font = SystemFonts.MessageBoxFont
        };
        var info = new Label { Text = "Devices Battery will be installed to:\r\n" + Dir, Left = 14, Top = 14, Width = 392, Height = 44 };
        var startup = new CheckBox { Text = "Start with Windows", Left = 14, Top = 66, Width = 392, Checked = StartupOn() };
        var ok = new Button { Text = "Install", Left = 240, Top = 100, Width = 80, DialogResult = DialogResult.None };
        var cancel = new Button { Text = "Cancel", Left = 326, Top = 100, Width = 80, DialogResult = DialogResult.Cancel };
        ok.Click += delegate
        {
            try { Install(startup.Checked); f.DialogResult = DialogResult.OK; }
            catch (Exception ex) { MessageBox.Show(f, ex.Message, "Install failed", MessageBoxButtons.OK, MessageBoxIcon.Error); }
        };
        f.AcceptButton = ok; f.CancelButton = cancel;
        f.Controls.AddRange(new Control[] { info, startup, ok, cancel });
        f.ShowDialog();
    }
}
