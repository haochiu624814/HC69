// DeskConsole - 主控台：系統資訊 / 音控台 / 螢幕黑屏 / Dock 快捷列 / 整點報時 / 專注模式
// MIT License, Copyright (c) 2026 HC69
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.NetworkInformation;
using Microsoft.Win32;
using System.Media;

namespace DeskConsole
{
public class ShortcutGroup
{
    public string Name = "";
    public List<string> Paths = new List<string>();
}

public class Settings
{
    public string HotkeySummon = "Ctrl+Alt+D";
    public string HotkeyBlackout = "Ctrl+Alt+B";
    public string HotkeyMute = "Ctrl+Alt+M";
    public string HotkeyDock = "Ctrl+Alt+K";
    public string HotkeyFocus = "Ctrl+Alt+F";

    public double Opacity = 0.88;
    public string DockSide = "Right";
    public int BlackoutMonitor = -1;
    public bool DockVisible = true;

    public List<ShortcutGroup> Groups = new List<ShortcutGroup>();

    public bool ChimeEnabled = true;
    public bool ChimeHalfHour = false;
    public bool ChimeAllDay = false;
    public string ChimeStart = "08:00";
    public string ChimeEnd = "22:00";
    public string ChimeSoundPath = "";
    public int ChimeVolume = 80;

    public bool FocusBlackout = true;
    public bool FocusMuteOthers = true;
    public bool FocusPauseChime = true;
    public bool FocusHideDock = true;
    public bool FocusLaunchPrograms = false;
    public int FocusMinutes = 0;
    public bool FocusAutoExit = true;

    public List<string> FocusWhitelist = new List<string>();
    public List<string> FocusLaunchPaths = new List<string>();

    public string SettingsPath()
    {
        try
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DeskConsole");
            if (!Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
            return Path.Combine(dir, "settings.txt");
        }
        catch
        {
            return "settings.txt";
        }
    }

    public void Load()
    {
        string path = SettingsPath();
        if (!File.Exists(path))
        {
            return;
        }

        try
        {
            string[] lines = File.ReadAllLines(path);
            ShortcutGroup currentGroup = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line))
                {
                    continue;
                }

                int idx = line.IndexOf('=');
                if (idx < 0)
                {
                    continue;
                }

                string key = line.Substring(0, idx).Trim().ToLowerInvariant();
                string val = line.Substring(idx + 1).Trim();

                if (key == "hotkeysummon") HotkeySummon = val;
                else if (key == "hotkeyblackout") HotkeyBlackout = val;
                else if (key == "hotkeymute") HotkeyMute = val;
                else if (key == "hotkeydock") HotkeyDock = val;
                else if (key == "hotkeyfocus") HotkeyFocus = val;
                else if (key == "opacity") double.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out Opacity);
                else if (key == "dockside") DockSide = val;
                else if (key == "blackoutmonitor") int.TryParse(val, out BlackoutMonitor);
                else if (key == "dockvisible") bool.TryParse(val, out DockVisible);
                else if (key == "chimeenabled") bool.TryParse(val, out ChimeEnabled);
                else if (key == "chimehalfhour") bool.TryParse(val, out ChimeHalfHour);
                else if (key == "chimeallday") bool.TryParse(val, out ChimeAllDay);
                else if (key == "chimestart") ChimeStart = val;
                else if (key == "chimeend") ChimeEnd = val;
                else if (key == "chimesoundpath") ChimeSoundPath = val;
                else if (key == "chimevolume") int.TryParse(val, out ChimeVolume);
                else if (key == "focusblackout") bool.TryParse(val, out FocusBlackout);
                else if (key == "focusmuteothers") bool.TryParse(val, out FocusMuteOthers);
                else if (key == "focuspausechime") bool.TryParse(val, out FocusPauseChime);
                else if (key == "focushidedock") bool.TryParse(val, out FocusHideDock);
                else if (key == "focuslaunchprograms") bool.TryParse(val, out FocusLaunchPrograms);
                else if (key == "focusminutes") int.TryParse(val, out FocusMinutes);
                else if (key == "focusautoexit") bool.TryParse(val, out FocusAutoExit);
                else if (key == "group")
                {
                    currentGroup = new ShortcutGroup();
                    currentGroup.Name = val;
                    Groups.Add(currentGroup);
                }
                else if (key == "grouppath")
                {
                    if (currentGroup != null)
                    {
                        currentGroup.Paths.Add(val);
                    }
                }
                else if (key == "whitelist")
                {
                    FocusWhitelist.Add(val);
                }
                else if (key == "focuslaunch")
                {
                    FocusLaunchPaths.Add(val);
                }
            }
        }
        catch
        {
        }
    }

    public void Save()
    {
        string path = SettingsPath();
        try
        {
            List<string> lines = new List<string>();
            lines.Add("hotkeySummon=" + HotkeySummon);
            lines.Add("hotkeyBlackout=" + HotkeyBlackout);
            lines.Add("hotkeyMute=" + HotkeyMute);
            lines.Add("hotkeyDock=" + HotkeyDock);
            lines.Add("hotkeyFocus=" + HotkeyFocus);
            lines.Add("opacity=" + Opacity.ToString(System.Globalization.CultureInfo.InvariantCulture));
            lines.Add("dockSide=" + DockSide);
            lines.Add("blackoutMonitor=" + BlackoutMonitor);
            lines.Add("dockVisible=" + DockVisible.ToString());
            lines.Add("chimeEnabled=" + ChimeEnabled.ToString());
            lines.Add("chimeHalfHour=" + ChimeHalfHour.ToString());
            lines.Add("chimeAllDay=" + ChimeAllDay.ToString());
            lines.Add("chimeStart=" + ChimeStart);
            lines.Add("chimeEnd=" + ChimeEnd);
            lines.Add("chimeSoundPath=" + ChimeSoundPath);
            lines.Add("chimeVolume=" + ChimeVolume);
            lines.Add("focusBlackout=" + FocusBlackout.ToString());
            lines.Add("focusMuteOthers=" + FocusMuteOthers.ToString());
            lines.Add("focusPauseChime=" + FocusPauseChime.ToString());
            lines.Add("focusHideDock=" + FocusHideDock.ToString());
            lines.Add("focusLaunchPrograms=" + FocusLaunchPrograms.ToString());
            lines.Add("focusMinutes=" + FocusMinutes);
            lines.Add("focusAutoExit=" + FocusAutoExit.ToString());

            for (int i = 0; i < FocusWhitelist.Count; i++)
            {
                lines.Add("whitelist=" + FocusWhitelist[i]);
            }
            for (int i = 0; i < FocusLaunchPaths.Count; i++)
            {
                lines.Add("focusLaunch=" + FocusLaunchPaths[i]);
            }
            for (int i = 0; i < Groups.Count; i++)
            {
                ShortcutGroup g = Groups[i];
                lines.Add("group=" + g.Name);
                for (int j = 0; j < g.Paths.Count; j++)
                {
                    lines.Add("groupPath=" + g.Paths[j]);
                }
            }

            File.WriteAllLines(path, lines.ToArray());
        }
        catch
        {
        }
    }
}

public static class HotkeyHelper
{
    [DllImport("user32.dll")]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    public const uint MOD_ALT = 1;
    public const uint MOD_CONTROL = 2;
    public const uint MOD_SHIFT = 4;
    public const uint MOD_WIN = 8;

    public static bool TryParse(string text, out uint modifiers, out uint vk)
    {
        modifiers = 0;
        vk = 0;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        string[] parts = text.Split(new char[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
        string keyPart = "";

        for (int i = 0; i < parts.Length; i++)
        {
            string p = parts[i].Trim().ToUpperInvariant();
            if (p == "CTRL" || p == "CONTROL")
            {
                modifiers |= MOD_CONTROL;
            }
            else if (p == "ALT")
            {
                modifiers |= MOD_ALT;
            }
            else if (p == "SHIFT")
            {
                modifiers |= MOD_SHIFT;
            }
            else if (p == "WIN")
            {
                modifiers |= MOD_WIN;
            }
            else
            {
                keyPart = parts[i].Trim();
            }
        }

        if (string.IsNullOrEmpty(keyPart))
        {
            return false;
        }

        string upper = keyPart.ToUpperInvariant();
        if (upper.Length == 1 && upper[0] >= 'A' && upper[0] <= 'Z')
        {
            vk = (uint)upper[0];
            return true;
        }
        if (upper.Length == 1 && upper[0] >= '0' && upper[0] <= '9')
        {
            vk = (uint)upper[0];
            return true;
        }

        if (upper.StartsWith("F") && upper.Length > 1)
        {
            int fNum = 0;
            if (int.TryParse(upper.Substring(1), out fNum))
            {
                if (fNum >= 1 && fNum <= 12)
                {
                    vk = (uint)(Keys.F1 + (fNum - 1));
                    return true;
                }
            }
        }

        if (upper == "SPACE") { vk = (uint)Keys.Space; return true; }
        if (upper == "ENTER") { vk = (uint)Keys.Return; return true; }
        if (upper == "ESC" || upper == "ESCAPE") { vk = (uint)Keys.Escape; return true; }
        if (upper == "TAB") { vk = (uint)Keys.Tab; return true; }
        if (upper == "LEFT") { vk = (uint)Keys.Left; return true; }
        if (upper == "RIGHT") { vk = (uint)Keys.Right; return true; }
        if (upper == "UP") { vk = (uint)Keys.Up; return true; }
        if (upper == "DOWN") { vk = (uint)Keys.Down; return true; }
        if (upper == "HOME") { vk = (uint)Keys.Home; return true; }
        if (upper == "END") { vk = (uint)Keys.End; return true; }
        if (upper == "PAGEUP") { vk = (uint)Keys.PageUp; return true; }
        if (upper == "PAGEDOWN") { vk = (uint)Keys.PageDown; return true; }
        if (upper == "INSERT") { vk = (uint)Keys.Insert; return true; }
        if (upper == "DELETE") { vk = (uint)Keys.Delete; return true; }

        Keys k;
        if (Enum.TryParse(keyPart, true, out k))
        {
            vk = (uint)k;
            return true;
        }

        return false;
    }

    public static string Format(Keys keyData)
    {
        bool ctrl = (keyData & Keys.Control) == Keys.Control;
        bool alt = (keyData & Keys.Alt) == Keys.Alt;
        bool shift = (keyData & Keys.Shift) == Keys.Shift;

        Keys baseKey = keyData & ~(Keys.Control | Keys.Alt | Keys.Shift);
        if (baseKey == Keys.None || baseKey == Keys.ControlKey || baseKey == Keys.Menu || baseKey == Keys.ShiftKey)
        {
            return null;
        }

        string s = "";
        if (ctrl) s += "Ctrl+";
        if (alt) s += "Alt+";
        if (shift) s += "Shift+";

        s += baseKey.ToString();
        return s;
    }
}

public static class NativeMethods
{
    [DllImport("user32.dll")]
    public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("kernel32.dll")]
    public static extern bool GetSystemTimes(out System.Runtime.InteropServices.ComTypes.FILETIME lpIdleTime, out System.Runtime.InteropServices.ComTypes.FILETIME lpKernelTime, out System.Runtime.InteropServices.ComTypes.FILETIME lpUserTime);

    [DllImport("kernel32.dll")]
    public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    [DllImport("kernel32.dll")]
    public static extern ulong GetTickCount64();

    public static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
    public const uint SWP_NOMOVE = 2;
    public const uint SWP_NOSIZE = 1;
    public const uint SWP_NOACTIVATE = 16;

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    public static void SendToBottom(Form f)
    {
        try
        {
            if (f != null && f.IsHandleCreated)
            {
                SetWindowPos(f.Handle, HWND_BOTTOM, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            }
        }
        catch
        {
        }
    }

    public static bool TryGetCpuPercent(ref ulong prevIdle, ref ulong prevKernel, ref ulong prevUser, out double percent)
    {
        percent = 0.0;
        try
        {
            System.Runtime.InteropServices.ComTypes.FILETIME idle, kernel, user;
            if (!GetSystemTimes(out idle, out kernel, out user))
            {
                return false;
            }

            ulong idleTime = ((ulong)idle.dwHighDateTime << 32) + (ulong)idle.dwLowDateTime;
            ulong kernelTime = ((ulong)kernel.dwHighDateTime << 32) + (ulong)kernel.dwLowDateTime;
            ulong userTime = ((ulong)user.dwHighDateTime << 32) + (ulong)user.dwLowDateTime;

            ulong sysIdle = idleTime - prevIdle;
            ulong sysKernel = kernelTime - prevKernel;
            ulong sysUser = userTime - prevUser;

            prevIdle = idleTime;
            prevKernel = kernelTime;
            prevUser = userTime;

            ulong sysTotal = sysKernel + sysUser;
            if (sysTotal > 0)
            {
                percent = (double)(sysTotal - sysIdle) * 100.0 / (double)sysTotal;
                if (percent < 0) percent = 0;
                if (percent > 100) percent = 100;
                return true;
            }
        }
        catch
        {
        }
        return false;
    }

    public static bool TryGetMemory(out double percent, out double usedGB, out double totalGB)
    {
        percent = 0.0;
        usedGB = 0.0;
        totalGB = 0.0;
        try
        {
            MEMORYSTATUSEX mem = new MEMORYSTATUSEX();
            mem.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref mem))
            {
                percent = mem.dwMemoryLoad;
                totalGB = (double)mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                usedGB = (double)(mem.ullTotalPhys - mem.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                return true;
            }
        }
        catch
        {
        }
        return false;
    }

    public static string FormatUptime()
    {
        try
        {
            ulong ticks = GetTickCount64();
            TimeSpan ts = TimeSpan.FromMilliseconds(ticks);
            return string.Format("{0}天 {1:D2}:{2:D2}:{3:D2}", ts.Days, ts.Hours, ts.Minutes, ts.Seconds);
        }
        catch
        {
            return "0天 00:00:00";
        }
    }
}

static class Program
{
    private static System.Threading.Mutex mutex;

    [STAThread]
    static void Main(string[] args)
    {
        bool createdNew = false;
        try
        {
            mutex = new System.Threading.Mutex(true, "DeskConsole_SingleInstance_Mutex_7C3A91", out createdNew);
        }
        catch
        {
            createdNew = true;
        }

        if (!createdNew)
        {
            MessageBox.Show("DeskConsole 已經在執行中", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        bool startTray = false;
        if (args != null)
        {
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != null && args[i].ToLowerInvariant() == "--tray")
                {
                    startTray = true;
                }
            }
        }

        Application.Run(new MainForm(startTray));
    }
}

public class MainForm : Form
{
    private Settings settings;
    private ChimeEngine chimeEngine;
    private DockForm dockForm;
    private AudioMixerPanel audioPanel;

    private NotifyIcon trayIcon;
    private ContextMenuStrip trayMenu;
    private Timer timer;

    private Label lblClock;
    private Label lblSysInfo;
    private Label lblCpu;
    private Label lblRam;
    private Label lblFocusStatus;
    private Label lblChimeStatus;
    private Label lblHint;

    private Button btnBlackout;
    private Button btnDock;
    private Button btnFocus;
    private Button btnSettings;
    private Button btnRefreshAudio;

    private ulong prevIdle = 0;
    private ulong prevKernel = 0;
    private ulong prevUser = 0;
    private long prevNetRecv = -1;
    private long prevNetSent = -1;
    private DateTime prevNetTime = DateTime.MinValue;

    private bool suppressBottomOnce = false;

    private bool focusActive = false;
    private DateTime focusStart = DateTime.MinValue;
    private bool focusAlerted = false;
    private bool dockWasVisible = false;
    private bool blackoutWasActiveByFocus = false;
    private Dictionary<string, bool> priorMute = new Dictionary<string, bool>();

    private const int HOTKEY_SUMMON = 1;
    private const int HOTKEY_BLACKOUT = 2;
    private const int HOTKEY_MUTE = 3;
    private const int HOTKEY_DOCK = 4;
    private const int HOTKEY_FOCUS = 5;

    public MainForm(bool startTray)
    {
        settings = new Settings();
        settings.Load();

        chimeEngine = new ChimeEngine(settings);
        dockForm = new DockForm(settings);

        InitializeComponentLayout();

        ApplySettingsToUI();

        RegisterHotkeys();

        timer = new Timer();
        timer.Interval = 1000;
        timer.Tick += new EventHandler(OnTimerTick);
        timer.Start();

        if (settings.DockVisible)
        {
            try { dockForm.Show(); } catch { }
        }

        if (startTray)
        {
            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false;
            this.Hide();
        }
    }

    private void InitializeComponentLayout()
    {
        this.Text = "DeskConsole 主控台";
        this.StartPosition = FormStartPosition.CenterScreen;
        this.Width = 580;
        this.Height = 700;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.BackColor = Color.FromArgb(30, 30, 34);
        this.ForeColor = Color.FromArgb(220, 220, 220);
        this.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Regular, GraphicsUnit.Point, 136);

        lblClock = new Label();
        lblClock.Font = new Font("Microsoft JhengHei", 20F, FontStyle.Bold, GraphicsUnit.Point, 136);
        lblClock.ForeColor = Color.White;
        lblClock.SetBounds(20, 15, 520, 45);
        this.Controls.Add(lblClock);

        lblCpu = new Label();
        lblCpu.SetBounds(20, 65, 250, 25);
        lblCpu.ForeColor = Color.FromArgb(200, 200, 200);
        this.Controls.Add(lblCpu);

        lblRam = new Label();
        lblRam.SetBounds(280, 65, 260, 25);
        lblRam.ForeColor = Color.FromArgb(200, 200, 200);
        this.Controls.Add(lblRam);

        lblSysInfo = new Label();
        lblSysInfo.SetBounds(20, 92, 520, 55);
        lblSysInfo.ForeColor = Color.FromArgb(200, 200, 200);
        this.Controls.Add(lblSysInfo);

        lblFocusStatus = new Label();
        lblFocusStatus.Font = new Font("Microsoft JhengHei", 12F, FontStyle.Bold, GraphicsUnit.Point, 136);
        lblFocusStatus.SetBounds(20, 155, 520, 30);
        lblFocusStatus.ForeColor = Color.Gray;
        this.Controls.Add(lblFocusStatus);

        lblChimeStatus = new Label();
        lblChimeStatus.SetBounds(20, 190, 520, 25);
        lblChimeStatus.ForeColor = Color.FromArgb(180, 180, 180);
        this.Controls.Add(lblChimeStatus);

        audioPanel = new AudioMixerPanel();
        audioPanel.SetBounds(20, 220, 520, 330);
        this.Controls.Add(audioPanel);

        int btnY = 560;
        int btnW = 95;
        int btnH = 30;
        int spacing = 10;
        int startX = 20;

        btnBlackout = new Button();
        btnBlackout.Text = "黑屏";
        btnBlackout.SetBounds(startX, btnY, btnW, btnH);
        btnBlackout.BackColor = Color.FromArgb(50, 50, 55);
        btnBlackout.ForeColor = Color.White;
        btnBlackout.FlatStyle = FlatStyle.Flat;
        btnBlackout.Click += new EventHandler(OnBtnBlackout);
        this.Controls.Add(btnBlackout);

        btnDock = new Button();
        btnDock.Text = "Dock 開關";
        btnDock.SetBounds(startX + btnW + spacing, btnY, btnW, btnH);
        btnDock.BackColor = Color.FromArgb(50, 50, 55);
        btnDock.ForeColor = Color.White;
        btnDock.FlatStyle = FlatStyle.Flat;
        btnDock.Click += new EventHandler(OnBtnDock);
        this.Controls.Add(btnDock);

        btnFocus = new Button();
        btnFocus.Text = "開始專注";
        btnFocus.SetBounds(startX + (btnW + spacing) * 2, btnY, btnW, btnH);
        btnFocus.BackColor = Color.FromArgb(50, 50, 55);
        btnFocus.ForeColor = Color.White;
        btnFocus.FlatStyle = FlatStyle.Flat;
        btnFocus.Click += new EventHandler(OnBtnFocus);
        this.Controls.Add(btnFocus);

        btnSettings = new Button();
        btnSettings.Text = "設定";
        btnSettings.SetBounds(startX + (btnW + spacing) * 3, btnY, btnW, btnH);
        btnSettings.BackColor = Color.FromArgb(50, 50, 55);
        btnSettings.ForeColor = Color.White;
        btnSettings.FlatStyle = FlatStyle.Flat;
        btnSettings.Click += new EventHandler(OnBtnSettings);
        this.Controls.Add(btnSettings);

        btnRefreshAudio = new Button();
        btnRefreshAudio.Text = "重新整理";
        btnRefreshAudio.SetBounds(startX + (btnW + spacing) * 4, btnY, btnW, btnH);
        btnRefreshAudio.BackColor = Color.FromArgb(50, 50, 55);
        btnRefreshAudio.ForeColor = Color.White;
        btnRefreshAudio.FlatStyle = FlatStyle.Flat;
        btnRefreshAudio.Click += new EventHandler(OnBtnRefreshAudio);
        this.Controls.Add(btnRefreshAudio);

        lblHint = new Label();
        lblHint.SetBounds(20, 600, 520, 45);
        lblHint.ForeColor = Color.Gray;
        this.Controls.Add(lblHint);

        SetupTray();
    }

    private void SetupTray()
    {
        trayMenu = new ContextMenuStrip();
        trayMenu.Items.Add("顯示/隱藏主控台", null, OnTrayToggleConsole);
        trayMenu.Items.Add("黑屏切換", null, OnTrayBlackout);
        trayMenu.Items.Add("Dock 開關", null, OnTrayDock);
        trayMenu.Items.Add("專注模式開關", null, OnTrayFocus);
        trayMenu.Items.Add("設定", null, OnTraySettings);
        
        ToolStripMenuItem runAtStartupItem = new ToolStripMenuItem("開機自動啟動", null, OnTrayToggleStartup);
        runAtStartupItem.Checked = IsRunAtStartupEnabled();
        trayMenu.Items.Add(runAtStartupItem);

        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("結束", null, OnTrayExit);

        trayIcon = new NotifyIcon();
        try
        {
            trayIcon.Icon = SystemIcons.Application;
        }
        catch
        {
        }
        trayIcon.Text = "DeskConsole";
        trayIcon.ContextMenuStrip = trayMenu;
        trayIcon.Visible = true;
        trayIcon.DoubleClick += new EventHandler(OnTrayToggleConsole);
    }

    private void ApplySettingsToUI()
    {
        try
        {
            this.Opacity = settings.Opacity;
        }
        catch
        {
        }

        UpdateHintLabel();
        if (chimeEngine != null)
        {
            lblChimeStatus.Text = chimeEngine.StatusText();
        }
    }

    private void UpdateHintLabel()
    {
        lblHint.Text = string.Format("熱鍵提示：召喚 [{0}] | 黑屏 [{1}] | 靜音 [{2}] | Dock [{3}] | 專注 [{4}]",
            settings.HotkeySummon, settings.HotkeyBlackout, settings.HotkeyMute, settings.HotkeyDock, settings.HotkeyFocus);
    }

    private void RegisterHotkeys()
    {
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_SUMMON); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_BLACKOUT); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_MUTE); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_DOCK); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_FOCUS); } catch { }

        RegisterSingleHotkey(settings.HotkeySummon, HOTKEY_SUMMON);
        RegisterSingleHotkey(settings.HotkeyBlackout, HOTKEY_BLACKOUT);
        RegisterSingleHotkey(settings.HotkeyMute, HOTKEY_MUTE);
        RegisterSingleHotkey(settings.HotkeyDock, HOTKEY_DOCK);
        RegisterSingleHotkey(settings.HotkeyFocus, HOTKEY_FOCUS);
    }

    private void RegisterSingleHotkey(string text, int id)
    {
        try
        {
            uint mod, vk;
            if (HotkeyHelper.TryParse(text, out mod, out vk))
            {
                HotkeyHelper.RegisterHotKey(this.Handle, id, mod, vk);
            }
        }
        catch
        {
        }
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_HOTKEY = 0x0312;
        if (m.Msg == WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == HOTKEY_SUMMON) ToggleConsole();
            else if (id == HOTKEY_BLACKOUT) Blackout.Toggle(settings);
            else if (id == HOTKEY_MUTE) audioPanel.ToggleMasterMute();
            else if (id == HOTKEY_DOCK) ToggleDock();
            else if (id == HOTKEY_FOCUS) ToggleFocus();
        }
        base.WndProc(ref m);
    }

    private void ToggleConsole()
    {
        if (this.Visible)
        {
            this.Hide();
            this.ShowInTaskbar = false;
        }
        else
        {
            suppressBottomOnce = true;
            this.Show();
            this.ShowInTaskbar = true;
            this.WindowState = FormWindowState.Normal;
            this.Activate();
        }
    }

    private void ToggleDock()
    {
        settings.DockVisible = !settings.DockVisible;
        if (settings.DockVisible)
        {
            try { dockForm.Show(); } catch { }
        }
        else
        {
            try { dockForm.Hide(); } catch { }
        }
        settings.Save();
    }

    private void OnBtnBlackout(object sender, EventArgs e)
    {
        Blackout.Toggle(settings);
    }

    private void OnBtnDock(object sender, EventArgs e)
    {
        ToggleDock();
    }

    private void OnBtnFocus(object sender, EventArgs e)
    {
        ToggleFocus();
    }

    private void OnBtnSettings(object sender, EventArgs e)
    {
        OpenSettings();
    }

    private void OnBtnRefreshAudio(object sender, EventArgs e)
    {
        try { audioPanel.RefreshMixer(); } catch { }
    }

    private void OpenSettings()
    {
        try
        {
            SettingsForm sf = new SettingsForm(settings, new Action(OnSettingsSaved));
            sf.ShowDialog(this);
        }
        catch
        {
        }
    }

    private void OnSettingsSaved()
    {
        ApplySettingsToUI();
        RegisterHotkeys();
        try { dockForm.ApplySettings(); } catch { }
        if (settings.DockVisible)
        {
            try { dockForm.Show(); } catch { }
        }
        else
        {
            try { dockForm.Hide(); } catch { }
        }
    }

    private void OnTimerTick(object sender, EventArgs e)
    {
        DateTime now = DateTime.Now;
        lblClock.Text = now.ToString("HH:mm:ss  yyyy/MM/dd");

        double cpu = 0.0;
        NativeMethods.TryGetCpuPercent(ref prevIdle, ref prevKernel, ref prevUser, out cpu);

        double ramPct = 0.0, ramUsed = 0.0, ramTotal = 0.0;
        NativeMethods.TryGetMemory(out ramPct, out ramUsed, out ramTotal);

        long netRecv = 0;
        long netSent = 0;
        try
        {
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus == OperationalStatus.Up && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                {
                    IPInterfaceStatistics stats = ni.GetIPStatistics();
                    netRecv += stats.BytesReceived;
                    netSent += stats.BytesSent;
                }
            }
        }
        catch
        {
        }

        double downSpeed = 0.0;
        double upSpeed = 0.0;
        if (prevNetRecv >= 0 && prevNetTime != DateTime.MinValue)
        {
            double seconds = (now - prevNetTime).TotalSeconds;
            if (seconds > 0)
            {
                downSpeed = (double)(netRecv - prevNetRecv) / seconds;
                upSpeed = (double)(netSent - prevNetSent) / seconds;
                if (downSpeed < 0) downSpeed = 0;
                if (upSpeed < 0) upSpeed = 0;
            }
        }
        prevNetRecv = netRecv;
        prevNetSent = netSent;
        prevNetTime = now;

        string netStr = "下行 " + FormatBytes(downSpeed) + "/s  上行 " + FormatBytes(upSpeed) + "/s";

        double driveFree = 0.0, driveTotal = 0.0;
        try
        {
            DriveInfo di = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));
            driveFree = (double)di.AvailableFreeSpace / (1024.0 * 1024.0 * 1024.0);
            driveTotal = (double)di.TotalSize / (1024.0 * 1024.0 * 1024.0);
        }
        catch
        {
        }

        string uptime = NativeMethods.FormatUptime();

        string cpuText = string.Format("CPU: {0:F1}%", cpu);
        string ramText = string.Format("RAM: {0:F1}% ({1:F1}/{2:F1} GB)", ramPct, ramUsed, ramTotal);

        lblCpu.Text = cpuText;
        lblRam.Text = ramText;
        if (cpu > 80.0)
        {
            lblCpu.ForeColor = Color.Red;
            lblCpu.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Bold, GraphicsUnit.Point, 136);
        }
        else
        {
            lblCpu.ForeColor = Color.FromArgb(200, 200, 200);
            lblCpu.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Regular, GraphicsUnit.Point, 136);
        }
        if (ramPct > 80.0)
        {
            lblRam.ForeColor = Color.Red;
            lblRam.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Bold, GraphicsUnit.Point, 136);
        }
        else
        {
            lblRam.ForeColor = Color.FromArgb(200, 200, 200);
            lblRam.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Regular, GraphicsUnit.Point, 136);
        }
        lblSysInfo.Text = string.Format("網路: {0}\n硬碟可用: {1:F1}/{2:F1} GB    系統運行時間: {3}",
            netStr, driveFree, driveTotal, uptime);

        if (focusActive)
        {
            TimeSpan elapsed = now - focusStart;
            string elapsedStr = string.Format("{0:D2}:{1:D2}", (int)elapsed.TotalMinutes, elapsed.Seconds);
            if (settings.FocusMinutes > 0)
            {
                int totalSec = settings.FocusMinutes * 60;
                int remSec = totalSec - (int)elapsed.TotalSeconds;
                if (remSec < 0) remSec = 0;
                string remStr = string.Format("{0:D2}:{1:D2}", remSec / 60, remSec % 60);
                lblFocusStatus.Text = string.Format("專注模式：開（已專注 {0} / 剩餘 {1}）", elapsedStr, remStr);
                lblFocusStatus.ForeColor = Color.FromArgb(50, 205, 50);

                if (remSec <= 0 && !focusAlerted)
                {
                    focusAlerted = true;
                    try { chimeEngine.PlayGentleAlert(); } catch { }
                    try { trayIcon.ShowBalloonTip(3000, "DeskConsole", "專注時間到", ToolTipIcon.Info); } catch { }
                    if (settings.FocusAutoExit)
                    {
                        ExitFocus();
                    }
                }
            }
            else
            {
                lblFocusStatus.Text = string.Format("專注模式：開（已專注 {0}）", elapsedStr);
                lblFocusStatus.ForeColor = Color.FromArgb(50, 205, 50);
            }
        }
        else
        {
            lblFocusStatus.Text = "專注模式：關";
            lblFocusStatus.ForeColor = Color.Gray;
        }

        try
        {
            lblChimeStatus.Text = chimeEngine.StatusText();
            bool pause = focusActive && settings.FocusPauseChime;
            chimeEngine.Check(now, pause);
        }
        catch
        {
        }
    }

    private string FormatBytes(double bytes)
    {
        if (bytes >= 1024.0 * 1024.0 * 1024.0)
        {
            return string.Format("{0:F2} GB", bytes / (1024.0 * 1024.0 * 1024.0));
        }
        else if (bytes >= 1024.0 * 1024.0)
        {
            return string.Format("{0:F2} MB", bytes / (1024.0 * 1024.0));
        }
        else if (bytes >= 1024.0)
        {
            return string.Format("{0:F2} KB", bytes / 1024.0);
        }
        else
        {
            return string.Format("{0:F0} B", bytes);
        }
    }

    private void ToggleFocus()
    {
        if (focusActive)
        {
            ExitFocus();
        }
        else
        {
            EnterFocus();
        }
    }

    private void EnterFocus()
    {
        focusActive = true;
        focusStart = DateTime.Now;
        focusAlerted = false;
        dockWasVisible = false;
        blackoutWasActiveByFocus = false;
        priorMute.Clear();

        if (settings.FocusBlackout && !Blackout.IsActive)
        {
            try
            {
                Blackout.ShowForFocus(settings);
                blackoutWasActiveByFocus = true;
            }
            catch
            {
            }
        }

        if (settings.FocusMuteOthers)
        {
            try
            {
                List<AudioApi.SessionInfo> sessions = AudioApi.GetSessions();
                if (sessions != null)
                {
                    for (int i = 0; i < sessions.Count; i++)
                    {
                        AudioApi.SessionInfo sess = sessions[i];
                        if (sess.IsSystemSounds) continue;

                        bool whitelisted = false;
                        if (sess.Name != null)
                        {
                            string cleanName = sess.Name;
                            if (cleanName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                cleanName = cleanName.Substring(0, cleanName.Length - 4);
                            }

                            for (int w = 0; w < settings.FocusWhitelist.Count; w++)
                            {
                                string wl = settings.FocusWhitelist[w];
                                if (string.Equals(wl, sess.Name, StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(wl, cleanName, StringComparison.OrdinalIgnoreCase))
                                {
                                    whitelisted = true;
                                    break;
                                }
                            }
                        }

                        if (!whitelisted && sess.Volume != null)
                        {
                            string key = sess.ProcessId.ToString() + "|" + sess.Name;
                            bool curMute = false;
                            try { sess.Volume.GetMute(out curMute); } catch { }
                            priorMute[key] = curMute;

                            try
                            {
                                Guid g = Guid.Empty;
                                sess.Volume.SetMute(true, ref g);
                            }
                            catch
                            {
                            }
                        }
                    }
                }
            }
            catch
            {
            }
        }

        if (settings.FocusHideDock && settings.DockVisible)
        {
            try
            {
                dockForm.Hide();
                dockWasVisible = true;
            }
            catch
            {
            }
        }

        if (settings.FocusLaunchPrograms)
        {
            for (int i = 0; i < settings.FocusLaunchPaths.Count; i++)
            {
                try
                {
                    string path = settings.FocusLaunchPaths[i];
                    if (!string.IsNullOrEmpty(path))
                    {
                        Process.Start(path);
                    }
                }
                catch
                {
                }
            }
        }

        btnFocus.Text = "結束專注";
    }

    private void ExitFocus()
    {
        focusActive = false;

        if (settings.FocusMuteOthers && priorMute.Count > 0)
        {
            try
            {
                List<AudioApi.SessionInfo> sessions = AudioApi.GetSessions();
                if (sessions != null)
                {
                    for (int i = 0; i < sessions.Count; i++)
                    {
                        AudioApi.SessionInfo sess = sessions[i];
                        string key = sess.ProcessId.ToString() + "|" + sess.Name;
                        if (priorMute.ContainsKey(key))
                        {
                            bool originalMute = priorMute[key];
                            try
                            {
                                Guid g = Guid.Empty;
                                sess.Volume.SetMute(originalMute, ref g);
                            }
                            catch
                            {
                            }
                        }
                    }
                }
            }
            catch
            {
            }
            priorMute.Clear();
        }

        if (blackoutWasActiveByFocus)
        {
            try
            {
                Blackout.HideIfShown();
            }
            catch
            {
            }
            blackoutWasActiveByFocus = false;
        }

        if (dockWasVisible && settings.DockVisible)
        {
            try
            {
                dockForm.Show();
                NativeMethods.SendToBottom(dockForm);
            }
            catch
            {
            }
            dockWasVisible = false;
        }

        btnFocus.Text = "開始專注";
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (!suppressBottomOnce)
        {
            NativeMethods.SendToBottom(this);
        }
        suppressBottomOnce = false;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            this.Hide();
            this.ShowInTaskbar = false;
            return;
        }
        base.OnFormClosing(e);
    }

    private void OnTrayToggleConsole(object sender, EventArgs e)
    {
        ToggleConsole();
    }

    private void OnTrayBlackout(object sender, EventArgs e)
    {
        Blackout.Toggle(settings);
    }

    private void OnTrayDock(object sender, EventArgs e)
    {
        ToggleDock();
    }

    private void OnTrayFocus(object sender, EventArgs e)
    {
        ToggleFocus();
    }

    private void OnTraySettings(object sender, EventArgs e)
    {
        OpenSettings();
    }

    private void OnTrayToggleStartup(object sender, EventArgs e)
    {
        ToolStripMenuItem item = sender as ToolStripMenuItem;
        if (item == null) return;
        bool newState = !item.Checked;
        SetRunAtStartup(newState);
        item.Checked = IsRunAtStartupEnabled();
    }

    private void OnTrayExit(object sender, EventArgs e)
    {
        try { trayIcon.Visible = false; } catch { }
        try { if (dockForm != null) dockForm.Close(); } catch { }
        Application.Exit();
    }

    private bool IsRunAtStartupEnabled()
    {
        try
        {
            RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", false);
            if (key != null)
            {
                object val = key.GetValue("DeskConsole");
                key.Close();
                return val != null;
            }
        }
        catch
        {
        }
        return false;
    }

    private void SetRunAtStartup(bool enable)
    {
        try
        {
            RegistryKey key = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true);
            if (key != null)
            {
                if (enable)
                {
                    string exePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
                    key.SetValue("DeskConsole", "\"" + exePath + "\" --tray");
                }
                else
                {
                    key.DeleteValue("DeskConsole", false);
                }
                key.Close();
            }
        }
        catch
        {
        }
    }
}

[ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorComObject
    {
    }

    [ComImport]
    [Guid("1BE09788-6894-4089-8586-9A2A6C265AC5")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr ppDevices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice ppEndpoint);

        [PreserveSig]
        int GetDevice(string pwstrId, out IMMDevice ppDevice);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IntPtr pClient);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IntPtr pClient);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);

        [PreserveSig]
        int OpenPropertyStore(int stgmAccess, out IntPtr ppProperties);

        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);

        [PreserveSig]
        int GetState(out int pdwState);
    }

    [ComImport]
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionManager2
    {
        [PreserveSig]
        int GetAudioSessionControl(ref Guid AudioSessionGuid, int StreamFlags, out IAudioSessionControl SessionControl);

        [PreserveSig]
        int GetSimpleAudioVolume(ref Guid AudioSessionGuid, int StreamFlags, out ISimpleAudioVolume AudioVolume);

        [PreserveSig]
        int GetSessionEnumerator(out IAudioSessionEnumerator SessionEnum);

        [PreserveSig]
        int RegisterSessionNotification(IntPtr SessionNotification);

        [PreserveSig]
        int UnregisterSessionNotification(IntPtr SessionNotification);

        [PreserveSig]
        int RegisterDuckNotification(string pszSessionId, IntPtr duckNotification);

        [PreserveSig]
        int UnregisterDuckNotification(IntPtr duckNotification);
    }

    [ComImport]
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionEnumerator
    {
        [PreserveSig]
        int GetCount(out int SessionCount);

        [PreserveSig]
        int GetSession(int SessionIndex, out IAudioSessionControl Session);
    }

    [ComImport]
    [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionControl
    {
        [PreserveSig]
        int GetState(out int pRetVal);

        [PreserveSig]
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);

        [PreserveSig]
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);

        [PreserveSig]
        int GetGroupingParam(out Guid pRetVal);

        [PreserveSig]
        int SetGroupingParam(ref Guid Override, ref Guid EventContext);

        [PreserveSig]
        int RegisterAudioSessionNotification(IntPtr NewNotification);

        [PreserveSig]
        int UnregisterAudioSessionNotification(IntPtr NewNotification);
    }

    [ComImport]
    [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionControl2 : IAudioSessionControl
    {
        [PreserveSig]
        new int GetState(out int pRetVal);

        [PreserveSig]
        new int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        new int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);

        [PreserveSig]
        new int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        new int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string Value, ref Guid EventContext);

        [PreserveSig]
        new int GetGroupingParam(out Guid pRetVal);

        [PreserveSig]
        new int SetGroupingParam(ref Guid Override, ref Guid EventContext);

        [PreserveSig]
        new int RegisterAudioSessionNotification(IntPtr NewNotification);

        [PreserveSig]
        new int UnregisterAudioSessionNotification(IntPtr NewNotification);

        [PreserveSig]
        int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        int GetProcessId(out uint pRetVal);

        [PreserveSig]
        int IsSystemSoundsSession();

        [PreserveSig]
        int SetDuckingPreference(bool optOut);
    }

    [ComImport]
    [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISimpleAudioVolume
    {
        [PreserveSig]
        int SetMasterVolume(float fLevel, ref Guid EventContext);

        [PreserveSig]
        int GetMasterVolume(out float pfLevel);

        [PreserveSig]
        int SetMute(bool bMute, ref Guid EventContext);

        [PreserveSig]
        int GetMute(out bool pbMute);
    }

    [ComImport]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig]
        int RegisterControlChangeNotify(IntPtr pNotify);

        [PreserveSig]
        int UnregisterControlChangeNotify(IntPtr pNotify);

        [PreserveSig]
        int GetChannelCount(out uint pnChannelCount);

        [PreserveSig]
        int SetMasterVolumeLevel(float fLevelDB, ref Guid pguidEventContext);

        [PreserveSig]
        int SetMasterVolumeLevelScalar(float fLevel, ref Guid pguidEventContext);

        [PreserveSig]
        int GetMasterVolumeLevel(out float pfLevelDB);

        [PreserveSig]
        int GetMasterVolumeLevelScalar(out float pfLevel);

        [PreserveSig]
        int SetChannelVolumeLevel(uint nChannel, float fLevelDB, ref Guid pguidEventContext);

        [PreserveSig]
        int SetChannelVolumeLevelScalar(uint nChannel, float fLevel, ref Guid pguidEventContext);

        [PreserveSig]
        int GetChannelVolumeLevel(uint nChannel, out float pfLevelDB);

        [PreserveSig]
        int GetChannelVolumeLevelScalar(uint nChannel, out float pfLevel);

        [PreserveSig]
        int SetMute(bool bMute, ref Guid pguidEventContext);

        [PreserveSig]
        int GetMute(out bool pbMute);

        [PreserveSig]
        int GetVolumeStepInfo(out uint pnStep, out uint pnStepCount);

        [PreserveSig]
        int VolumeStepUp(ref Guid pguidEventContext);

        [PreserveSig]
        int VolumeStepDown(ref Guid pguidEventContext);

        [PreserveSig]
        int GetVolumeState(out uint state);

        [PreserveSig]
        int QueryHardwareSupport(out uint pdwHardwareSupportMask);

        [PreserveSig]
        int GetVolumeRange(out float pfMinDB, out float pfMaxDB, out float pfMaxDBDelta);
    }

    internal static class AudioApi
    {
        public static IAudioEndpointVolume GetEndpointVolume()
        {
            try
            {
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                IMMDevice endpoint = null;
                try
                {
                    int hr = enumerator.GetDefaultAudioEndpoint(0, 1, out endpoint);
                    if (hr != 0 || endpoint == null)
                    {
                        return null;
                    }

                    Guid iid = typeof(IAudioEndpointVolume).GUID;
                    object obj;
                    hr = endpoint.Activate(ref iid, 23, IntPtr.Zero, out obj);
                    if (hr != 0 || obj == null)
                    {
                        return null;
                    }

                    return (IAudioEndpointVolume)obj;
                }
                finally
                {
                    if (endpoint != null)
                    {
                        Marshal.ReleaseComObject(endpoint);
                    }
                    Marshal.ReleaseComObject(enumerator);
                }
            }
            catch
            {
                return null;
            }
        }

        public class SessionInfo
        {
            public string Name;
            public uint ProcessId;
            public ISimpleAudioVolume Volume;
            public float Level;
            public bool Muted;
            public bool IsSystemSounds;
        }

        public static List<SessionInfo> GetSessions()
        {
            List<SessionInfo> list = new List<SessionInfo>();
            IMMDeviceEnumerator enumerator = null;
            IMMDevice endpoint = null;
            IAudioSessionManager2 mgr = null;
            IAudioSessionEnumerator sessionEnum = null;
            try
            {
                enumerator = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                if (enumerator.GetDefaultAudioEndpoint(0, 1, out endpoint) != 0 || endpoint == null)
                {
                    return list;
                }

                Guid iidMgr = typeof(IAudioSessionManager2).GUID;
                object objMgr;
                if (endpoint.Activate(ref iidMgr, 23, IntPtr.Zero, out objMgr) != 0 || objMgr == null)
                {
                    return list;
                }
                mgr = (IAudioSessionManager2)objMgr;

                if (mgr.GetSessionEnumerator(out sessionEnum) != 0 || sessionEnum == null)
                {
                    return list;
                }

                int count = 0;
                if (sessionEnum.GetCount(out count) != 0)
                {
                    return list;
                }

                for (int i = 0; i < count; i++)
                {
                    IAudioSessionControl ctrl = null;
                    IAudioSessionControl2 ctrl2 = null;
                    ISimpleAudioVolume vol = null;
                    try
                    {
                        if (sessionEnum.GetSession(i, out ctrl) != 0 || ctrl == null)
                        {
                            continue;
                        }

                        ctrl2 = ctrl as IAudioSessionControl2;
                        if (ctrl2 == null)
                        {
                            Marshal.ReleaseComObject(ctrl);
                            continue;
                        }

                        vol = ctrl as ISimpleAudioVolume;
                        if (vol == null)
                        {
                            Marshal.ReleaseComObject(ctrl2);
                            continue;
                        }

                        float level = 0f;
                        if (vol.GetMasterVolume(out level) != 0)
                        {
                            Marshal.ReleaseComObject(ctrl2);
                            continue;
                        }

                        bool muted = false;
                        vol.GetMute(out muted);

                        uint pid = 0;
                        ctrl2.GetProcessId(out pid);

                        bool isSys = false;
                        if (ctrl2.IsSystemSoundsSession() == 0)
                        {
                            isSys = true;
                        }

                        string name = null;
                        if (isSys)
                        {
                            name = "系統音效";
                        }
                        else if (pid != 0)
                        {
                            try
                            {
                                Process p = Process.GetProcessById((int)pid);
                                if (p != null)
                                {
                                    name = p.ProcessName;
                                }
                            }
                            catch
                            {
                            }
                        }

                        if (string.IsNullOrEmpty(name))
                        {
                            string dispName;
                            if (ctrl2.GetDisplayName(out dispName) == 0 && !string.IsNullOrEmpty(dispName))
                            {
                                name = dispName;
                            }
                        }

                        if (string.IsNullOrEmpty(name))
                        {
                            if (pid != 0)
                            {
                                name = "PID " + pid.ToString();
                            }
                            else
                            {
                                name = "未命名行程";
                            }
                        }

                        SessionInfo info = new SessionInfo();
                        info.Name = name;
                        info.ProcessId = pid;
                        info.Volume = vol;
                        info.Level = level;
                        info.Muted = muted;
                        info.IsSystemSounds = isSys;
                        list.Add(info);

                        Marshal.ReleaseComObject(ctrl2);
                    }
                    catch
                    {
                        if (ctrl2 != null)
                        {
                            try { Marshal.ReleaseComObject(ctrl2); } catch { }
                        }
                        else if (ctrl != null)
                        {
                            try { Marshal.ReleaseComObject(ctrl); } catch { }
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (sessionEnum != null) { try { Marshal.ReleaseComObject(sessionEnum); } catch { } }
                if (mgr != null) { try { Marshal.ReleaseComObject(mgr); } catch { } }
                if (endpoint != null) { try { Marshal.ReleaseComObject(endpoint); } catch { } }
                if (enumerator != null) { try { Marshal.ReleaseComObject(enumerator); } catch { } }
            }
            return list;
        }
    }

    public class AudioMixerPanel : UserControl
    {
        private Panel topPanel;
        private Label lblMasterTitle;
        private TrackBar tbMaster;
        private Label lblMasterVal;
        private CheckBox chkMasterMute;
        private Button btnRefresh;
        private Panel scrollPanel;
        private Label lblError;
        private System.Windows.Forms.Timer timerRefresh;

        private bool updating;
        private bool userInteracting;
        private List<AudioApi.SessionInfo> currentSessions;

        public AudioMixerPanel()
        {
            this.BackColor = Color.FromArgb(30, 30, 34);
            this.ForeColor = Color.FromArgb(220, 220, 225);
            this.currentSessions = new List<AudioApi.SessionInfo>();

            this.topPanel = new Panel();
            this.topPanel.Dock = DockStyle.Top;
            this.topPanel.Height = 45;
            this.topPanel.BackColor = Color.FromArgb(35, 35, 40);

            this.lblMasterTitle = new Label();
            this.lblMasterTitle.Text = "主音量";
            this.lblMasterTitle.ForeColor = Color.FromArgb(220, 220, 225);
            this.lblMasterTitle.Location = new Point(10, 12);
            this.lblMasterTitle.Size = new Size(55, 20);

            this.tbMaster = new TrackBar();
            this.tbMaster.Location = new Point(70, 8);
            this.tbMaster.Size = new Size(200, 30);
            this.tbMaster.Minimum = 0;
            this.tbMaster.Maximum = 100;
            this.tbMaster.TickStyle = TickStyle.None;
            this.tbMaster.MouseDown += new MouseEventHandler(OnTrackBarMouseDown);
            this.tbMaster.MouseUp += new MouseEventHandler(OnTrackBarMouseUp);
            this.tbMaster.Scroll += new EventHandler(OnMasterScroll);

            this.lblMasterVal = new Label();
            this.lblMasterVal.Text = "0%";
            this.lblMasterVal.ForeColor = Color.FromArgb(220, 220, 225);
            this.lblMasterVal.Location = new Point(275, 12);
            this.lblMasterVal.Size = new Size(40, 20);

            this.chkMasterMute = new CheckBox();
            this.chkMasterMute.Text = "靜音";
            this.chkMasterMute.ForeColor = Color.FromArgb(220, 220, 225);
            this.chkMasterMute.Location = new Point(320, 11);
            this.chkMasterMute.Size = new Size(60, 22);
            this.chkMasterMute.MouseDown += new MouseEventHandler(OnMuteMouseDown);
            this.chkMasterMute.MouseUp += new MouseEventHandler(OnMuteMouseUp);
            this.chkMasterMute.CheckedChanged += new EventHandler(OnMasterMuteChanged);

            this.btnRefresh = new Button();
            this.btnRefresh.Text = "重新整理";
            this.btnRefresh.ForeColor = Color.FromArgb(220, 220, 225);
            this.btnRefresh.BackColor = Color.FromArgb(50, 50, 60);
            this.btnRefresh.FlatStyle = FlatStyle.Flat;
            this.btnRefresh.Location = new Point(390, 9);
            this.btnRefresh.Size = new Size(75, 26);
            this.btnRefresh.Click += new EventHandler(OnRefreshClick);

            this.topPanel.Controls.Add(this.lblMasterTitle);
            this.topPanel.Controls.Add(this.tbMaster);
            this.topPanel.Controls.Add(this.lblMasterVal);
            this.topPanel.Controls.Add(this.chkMasterMute);
            this.topPanel.Controls.Add(this.btnRefresh);

            this.scrollPanel = new Panel();
            this.scrollPanel.Dock = DockStyle.Fill;
            this.scrollPanel.AutoScroll = true;
            this.scrollPanel.BackColor = Color.FromArgb(30, 30, 34);

            this.lblError = new Label();
            this.lblError.Text = "無法取得音訊裝置（此功能需在 Windows 上執行）";
            this.lblError.ForeColor = Color.FromArgb(200, 100, 100);
            this.lblError.Location = new Point(20, 20);
            this.lblError.Size = new Size(400, 30);
            this.lblError.Visible = false;

            this.scrollPanel.Controls.Add(this.lblError);

            this.Controls.Add(this.scrollPanel);
            this.Controls.Add(this.topPanel);

            this.timerRefresh = new System.Windows.Forms.Timer();
            this.timerRefresh.Interval = 4000;
            this.timerRefresh.Tick += new EventHandler(OnTimerTick);
            this.timerRefresh.Start();

            try
            {
                RefreshMixer();
            }
            catch
            {
            }
        }

        private void OnTrackBarMouseDown(object sender, MouseEventArgs e)
        {
            this.userInteracting = true;
        }

        private void OnTrackBarMouseUp(object sender, MouseEventArgs e)
        {
            this.userInteracting = false;
        }

        private void OnMuteMouseDown(object sender, MouseEventArgs e)
        {
            this.userInteracting = true;
        }

        private void OnMuteMouseUp(object sender, MouseEventArgs e)
        {
            this.userInteracting = false;
        }

        private void OnRefreshClick(object sender, EventArgs e)
        {
            RefreshMixer();
        }

        private void OnTimerTick(object sender, EventArgs e)
        {
            if (!this.userInteracting)
            {
                RefreshMixer();
            }
        }

        private void OnMasterScroll(object sender, EventArgs e)
        {
            if (this.updating)
            {
                return;
            }

            try
            {
                float scalar = (float)this.tbMaster.Value / 100f;
                this.lblMasterVal.Text = this.tbMaster.Value.ToString() + "%";
                IAudioEndpointVolume endpoint = AudioApi.GetEndpointVolume();
                if (endpoint != null)
                {
                    Guid guid = Guid.Empty;
                    endpoint.SetMasterVolumeLevelScalar(scalar, ref guid);
                    Marshal.ReleaseComObject(endpoint);
                }
            }
            catch
            {
            }
        }

        private void OnMasterMuteChanged(object sender, EventArgs e)
        {
            if (this.updating)
            {
                return;
            }

            try
            {
                bool muted = this.chkMasterMute.Checked;
                IAudioEndpointVolume endpoint = AudioApi.GetEndpointVolume();
                if (endpoint != null)
                {
                    Guid guid = Guid.Empty;
                    endpoint.SetMute(muted, ref guid);
                    Marshal.ReleaseComObject(endpoint);
                }
            }
            catch
            {
            }
        }

        public void ToggleMasterMute()
        {
            try
            {
                IAudioEndpointVolume endpoint = AudioApi.GetEndpointVolume();
                if (endpoint != null)
                {
                    bool muted = false;
                    endpoint.GetMute(out muted);
                    Guid guid = Guid.Empty;
                    endpoint.SetMute(!muted, ref guid);
                    Marshal.ReleaseComObject(endpoint);
                }
                RefreshMixer();
            }
            catch
            {
            }
        }

        public void RefreshMixer()
        {
            if (this.userInteracting)
            {
                return;
            }

            this.updating = true;
            try
            {
                IAudioEndpointVolume endpoint = AudioApi.GetEndpointVolume();
                if (endpoint == null)
                {
                    this.lblError.Visible = true;
                    this.tbMaster.Enabled = false;
                    this.chkMasterMute.Enabled = false;
                    this.updating = false;
                    return;
                }

                this.lblError.Visible = false;
                this.tbMaster.Enabled = true;
                this.chkMasterMute.Enabled = true;

                float masterLevel = 0f;
                endpoint.GetMasterVolumeLevelScalar(out masterLevel);
                bool masterMute = false;
                endpoint.GetMute(out masterMute);
                Marshal.ReleaseComObject(endpoint);

                int masterVal = (int)(masterLevel * 100f + 0.5f);
                if (masterVal < 0) masterVal = 0;
                if (masterVal > 100) masterVal = 100;

                this.tbMaster.Value = masterVal;
                this.lblMasterVal.Text = masterVal.ToString() + "%";
                this.chkMasterMute.Checked = masterMute;

                List<AudioApi.SessionInfo> newSessions = AudioApi.GetSessions();
                this.currentSessions = newSessions;
                RebuildSessionRows();
            }
            catch
            {
            }
            finally
            {
                this.updating = false;
            }
        }

        private void RebuildSessionRows()
        {
            List<Control> toRemove = new List<Control>();
            foreach (Control c in this.scrollPanel.Controls)
            {
                if (c != this.lblError)
                {
                    toRemove.Add(c);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                this.scrollPanel.Controls.Remove(toRemove[i]);
                toRemove[i].Dispose();
            }

            int y = 10;
            for (int i = 0; i < this.currentSessions.Count; i++)
            {
                AudioApi.SessionInfo session = this.currentSessions[i];

                Label lblName = new Label();
                lblName.Text = session.Name;
                lblName.ForeColor = Color.FromArgb(220, 220, 225);
                lblName.Location = new Point(10, y + 4);
                lblName.Size = new Size(150, 20);
                lblName.AutoEllipsis = true;

                TrackBar tb = new TrackBar();
                tb.Location = new Point(165, y);
                tb.Size = new Size(180, 30);
                tb.Minimum = 0;
                tb.Maximum = 100;
                tb.TickStyle = TickStyle.None;
                int sval = (int)(session.Level * 100f + 0.5f);
                if (sval < 0) sval = 0;
                if (sval > 100) sval = 100;
                tb.Value = sval;
                tb.Tag = session;
                tb.MouseDown += new MouseEventHandler(OnTrackBarMouseDown);
                tb.MouseUp += new MouseEventHandler(OnTrackBarMouseUp);
                tb.Scroll += new EventHandler(OnSessionScroll);

                Label lblVal = new Label();
                lblVal.Text = sval.ToString() + "%";
                lblVal.ForeColor = Color.FromArgb(220, 220, 225);
                lblVal.Location = new Point(350, y + 4);
                lblVal.Size = new Size(40, 20);
                tb.Tag = session;

                CheckBox chk = new CheckBox();
                chk.Text = "靜音";
                chk.ForeColor = Color.FromArgb(220, 220, 225);
                chk.Location = new Point(395, y + 3);
                chk.Size = new Size(60, 22);
                chk.Checked = session.Muted;
                chk.Tag = session;
                chk.MouseDown += new MouseEventHandler(OnMuteMouseDown);
                chk.MouseUp += new MouseEventHandler(OnMuteMouseUp);
                chk.CheckedChanged += new EventHandler(OnSessionMuteChanged);

                this.scrollPanel.Controls.Add(lblName);
                this.scrollPanel.Controls.Add(tb);
                this.scrollPanel.Controls.Add(lblVal);
                this.scrollPanel.Controls.Add(chk);

                y += 35;
            }
        }

        private void OnSessionScroll(object sender, EventArgs e)
        {
            if (this.updating)
            {
                return;
            }

            TrackBar tb = sender as TrackBar;
            if (tb == null)
            {
                return;
            }

            AudioApi.SessionInfo session = tb.Tag as AudioApi.SessionInfo;
            if (session == null || session.Volume == null)
            {
                return;
            }

            try
            {
                float scalar = (float)tb.Value / 100f;
                Guid guid = Guid.Empty;
                session.Volume.SetMasterVolume(scalar, ref guid);

                foreach (Control c in this.scrollPanel.Controls)
                {
                    if (c is Label && c.Location.X == 350)
                    {
                        Control potentialTb = this.scrollPanel.GetChildAtPoint(new Point(170, c.Location.Y - 4));
                        if (potentialTb == tb)
                        {
                            c.Text = tb.Value.ToString() + "%";
                            break;
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private void OnSessionMuteChanged(object sender, EventArgs e)
        {
            if (this.updating)
            {
                return;
            }

            CheckBox chk = sender as CheckBox;
            if (chk == null)
            {
                return;
            }

            AudioApi.SessionInfo session = chk.Tag as AudioApi.SessionInfo;
            if (session == null || session.Volume == null)
            {
                return;
            }

            try
            {
                bool muted = chk.Checked;
                Guid guid = Guid.Empty;
                session.Volume.SetMute(muted, ref guid);
            }
            catch
            {
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (this.timerRefresh != null)
                {
                    this.timerRefresh.Stop();
                    this.timerRefresh.Dispose();
                }
            }
            base.Dispose(disposing);
        }
    }

internal static class BlackoutNative
    {
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }
    }

    public static class Blackout
    {
        private static BlackoutForm current;

        public static bool IsActive
        {
            get { return current != null && !current.IsDisposed; }
        }

        public static void Toggle(Settings s)
        {
            if (IsActive)
            {
                HideIfShown();
            }
            else
            {
                ShowForFocus(s);
            }
        }

        public static void ShowForFocus(Settings s)
        {
            if (IsActive)
            {
                return;
            }

            Screen targetScreen = null;
            if (s.BlackoutMonitor > 0 && s.BlackoutMonitor <= Screen.AllScreens.Length)
            {
                targetScreen = Screen.AllScreens[s.BlackoutMonitor - 1];
            }
            else
            {
                targetScreen = PickAutoScreen();
            }

            current = new BlackoutForm(targetScreen);
            current.Show();
        }

        public static void HideIfShown()
        {
            if (IsActive)
            {
                current.Close();
                current = null;
            }
        }

        private static Screen PickAutoScreen()
        {
            Rectangle fgRect = Rectangle.Empty;
            bool hasFg = false;
            try
            {
                IntPtr hwnd = BlackoutNative.GetForegroundWindow();
                if (hwnd != IntPtr.Zero)
                {
                    BlackoutNative.RECT r;
                    if (BlackoutNative.GetWindowRect(hwnd, out r))
                    {
                        fgRect = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                        hasFg = true;
                    }
                }
            }
            catch (Exception)
            {
            }

            if (hasFg)
            {
                Screen fullScreenMatch = null;
                for (int i = 0; i < Screen.AllScreens.Length; i++)
                {
                    Screen scr = Screen.AllScreens[i];
                    Rectangle inter = Rectangle.Intersect(scr.Bounds, fgRect);
                    long interArea = (long)inter.Width * inter.Height;
                    long scrArea = (long)scr.Bounds.Width * scr.Bounds.Height;
                    if (scrArea > 0 && ((double)interArea / scrArea) >= 0.95)
                    {
                        fullScreenMatch = scr;
                        break;
                    }
                }

                if (fullScreenMatch != null)
                {
                    for (int i = 0; i < Screen.AllScreens.Length; i++)
                    {
                        Screen scr = Screen.AllScreens[i];
                        if (!scr.Equals(fullScreenMatch) && !scr.Primary)
                        {
                            return scr;
                        }
                    }

                    for (int i = 0; i < Screen.AllScreens.Length; i++)
                    {
                        Screen scr = Screen.AllScreens[i];
                        if (!scr.Equals(fullScreenMatch))
                        {
                            return scr;
                        }
                    }

                    return fullScreenMatch;
                }
            }

            for (int i = 0; i < Screen.AllScreens.Length; i++)
            {
                Screen scr = Screen.AllScreens[i];
                if (!scr.Primary)
                {
                    return scr;
                }
            }

            return Screen.PrimaryScreen;
        }
    }

    public class BlackoutForm : Form
    {
        private Label lblHint;

        public BlackoutForm(Screen screen)
        {
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.Black;
            TopMost = true;
            ShowInTaskbar = false;
            Bounds = screen.Bounds;
            KeyPreview = true;

            lblHint = new Label();
            lblHint.Text = "按 Esc、快捷鍵或雙擊滑鼠離開黑屏";
            lblHint.ForeColor = Color.FromArgb(60, 60, 60);
            lblHint.BackColor = Color.Transparent;
            lblHint.AutoSize = true;
            lblHint.Font = new Font("Microsoft JhengHei", 12f, FontStyle.Regular);
            
            lblHint.Location = new Point((Bounds.Width - 300) / 2, Bounds.Height - 80);
            Controls.Add(lblHint);

            KeyDown += OnFormKeyDown;
            DoubleClick += OnFormDoubleClick;
            lblHint.DoubleClick += OnFormDoubleClick;
            FormClosed += OnFormClosedEvent;
        }

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        }

        private void OnFormDoubleClick(object sender, EventArgs e)
        {
            Close();
        }

        private void OnFormClosedEvent(object sender, FormClosedEventArgs e)
        {
        }
    }

    public class GroupEditForm : Form
    {
        private ShortcutGroup group;
        private Action onSaved;
        private Settings settings;

        private TextBox txtName;
        private ListBox lstPaths;
        private Button btnAdd;
        private Button btnRemove;
        private Button btnSave;
        private Button btnCancel;

        public GroupEditForm(ShortcutGroup group, Action onSaved, Settings settings)
        {
            this.group = group;
            this.onSaved = onSaved;
            this.settings = settings;

            Text = "編輯捷徑群組";
            Size = new Size(500, 400);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(30, 30, 34);
            ForeColor = Color.White;

            Label lblName = new Label();
            lblName.Text = "群組名稱：";
            lblName.Location = new Point(20, 20);
            lblName.AutoSize = true;
            lblName.ForeColor = Color.White;
            Controls.Add(lblName);

            txtName = new TextBox();
            txtName.Location = new Point(100, 18);
            txtName.Size = new Size(360, 25);
            txtName.BackColor = Color.FromArgb(45, 45, 48);
            txtName.ForeColor = Color.White;
            if (group != null)
            {
                txtName.Text = group.Name;
            }
            Controls.Add(txtName);

            Label lblPaths = new Label();
            lblPaths.Text = "包含路徑：";
            lblPaths.Location = new Point(20, 60);
            lblPaths.AutoSize = true;
            lblPaths.ForeColor = Color.White;
            Controls.Add(lblPaths);

            lstPaths = new ListBox();
            lstPaths.Location = new Point(100, 60);
            lstPaths.Size = new Size(360, 220);
            lstPaths.BackColor = Color.FromArgb(45, 45, 48);
            lstPaths.ForeColor = Color.White;
            if (group != null && group.Paths != null)
            {
                for (int i = 0; i < group.Paths.Count; i++)
                {
                    lstPaths.Items.Add(group.Paths[i]);
                }
            }
            Controls.Add(lstPaths);

            btnAdd = new Button();
            btnAdd.Text = "新增程式";
            btnAdd.Location = new Point(100, 290);
            btnAdd.Size = new Size(90, 30);
            btnAdd.BackColor = Color.FromArgb(51, 51, 55);
            btnAdd.ForeColor = Color.White;
            btnAdd.FlatStyle = FlatStyle.Flat;
            btnAdd.Click += OnAddClick;
            Controls.Add(btnAdd);

            btnRemove = new Button();
            btnRemove.Text = "移除選取";
            btnRemove.Location = new Point(200, 290);
            btnRemove.Size = new Size(90, 30);
            btnRemove.BackColor = Color.FromArgb(51, 51, 55);
            btnRemove.ForeColor = Color.White;
            btnRemove.FlatStyle = FlatStyle.Flat;
            btnRemove.Click += OnRemoveClick;
            Controls.Add(btnRemove);

            btnSave = new Button();
            btnSave.Text = "儲存";
            btnSave.Location = new Point(280, 335);
            btnSave.Size = new Size(90, 30);
            btnSave.BackColor = Color.FromArgb(0, 122, 204);
            btnSave.ForeColor = Color.White;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.Click += OnSaveClick;
            Controls.Add(btnSave);

            btnCancel = new Button();
            btnCancel.Text = "取消";
            btnCancel.Location = new Point(380, 335);
            btnCancel.Size = new Size(80, 30);
            btnCancel.BackColor = Color.FromArgb(51, 51, 55);
            btnCancel.ForeColor = Color.White;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.Click += OnCancelClick;
            Controls.Add(btnCancel);
        }

        private void OnAddClick(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Multiselect = true;
            ofd.Filter = "所有檔案 (*.*)|*.*";
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                for (int i = 0; i < ofd.FileNames.Length; i++)
                {
                    string path = ofd.FileNames[i];
                    bool exists = false;
                    for (int j = 0; j < lstPaths.Items.Count; j++)
                    {
                        if (string.Compare(lstPaths.Items[j].ToString(), path, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (!exists)
                    {
                        lstPaths.Items.Add(path);
                    }
                }
            }
        }

        private void OnRemoveClick(object sender, EventArgs e)
        {
            int idx = lstPaths.SelectedIndex;
            if (idx >= 0)
            {
                lstPaths.Items.RemoveAt(idx);
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            string name = txtName.Text.Trim();
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("群組名稱不可為空。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (lstPaths.Items.Count == 0)
            {
                MessageBox.Show("請至少包含一個程式路徑。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            group.Name = name;
            group.Paths = new List<string>();
            for (int i = 0; i < lstPaths.Items.Count; i++)
            {
                group.Paths.Add(lstPaths.Items[i].ToString());
            }

            settings.Save();
            if (onSaved != null)
            {
                onSaved();
            }
            Close();
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            Close();
        }
    }

    public class DockForm : Form
    {
        private Settings settings;
        private Panel pnlContainer;
        private Label lblEmpty;
        private ToolTip toolTip;

        public DockForm(Settings s)
        {
            settings = s;
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None;
            Opacity = settings.Opacity;
            BackColor = Color.FromArgb(30, 30, 34);
            TopMost = false;
            ShowInTaskbar = false;
            AllowDrop = true;

            toolTip = new ToolTip();

            pnlContainer = new Panel();
            pnlContainer.Dock = DockStyle.Fill;
            pnlContainer.AutoScroll = true;
            pnlContainer.AllowDrop = true;
            pnlContainer.DragEnter += OnPanelDragEnter;
            pnlContainer.DragDrop += OnPanelDragDrop;
            Controls.Add(pnlContainer);

            lblEmpty = new Label();
            lblEmpty.Text = "拖放程式到這裡";
            lblEmpty.ForeColor = Color.FromArgb(120, 120, 125);
            lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            lblEmpty.Dock = DockStyle.Fill;
            lblEmpty.Enabled = false;
            pnlContainer.Controls.Add(lblEmpty);

            AllowDrop = true;
            DragEnter += OnPanelDragEnter;
            DragDrop += OnPanelDragDrop;

            RebuildUI();
            ApplySettings();

            Shown += OnDockShown;
        }

        private void OnDockShown(object sender, EventArgs e)
        {
            NativeMethods.SendToBottom(this);
        }

        public void ApplySettings()
        {
            Opacity = settings.Opacity;
            RebuildUI();
            Reposition();
            NativeMethods.SendToBottom(this);
        }

        private void Reposition()
        {
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int iconSize = 48;
            int spacing = 6;
            int count = 0;
            if (settings.Groups != null)
            {
                count = settings.Groups.Count + 1; // +1 for "+" button
            }
            else
            {
                count = 1;
            }

            int calcHeight = count * (iconSize + spacing) + 20;
            if (calcHeight < 140)
            {
                calcHeight = 140;
            }
            if (calcHeight > wa.Height)
            {
                calcHeight = wa.Height;
            }

            int width = 64;
            int height = calcHeight;
            int x = 0;
            if (string.Compare(settings.DockSide, "right", StringComparison.OrdinalIgnoreCase) == 0)
            {
                x = wa.Right - width;
            }
            else
            {
                x = wa.Left;
            }
            int y = wa.Top + (wa.Height - height) / 2;

            SetBounds(x, y, width, height);
        }

        private void RebuildUI()
        {
            pnlContainer.Controls.Clear();
            pnlContainer.Controls.Add(lblEmpty);

            bool hasGroups = settings.Groups != null && settings.Groups.Count > 0;
            lblEmpty.Visible = !hasGroups;

            int yPos = 10;
            int iconSize = 48;
            int spacing = 6;

            if (hasGroups)
            {
                for (int i = 0; i < settings.Groups.Count; i++)
                {
                    ShortcutGroup g = settings.Groups[i];
                    Button btn = CreateGroupButton(g, i);
                    btn.Location = new Point((64 - iconSize) / 2, yPos);
                    pnlContainer.Controls.Add(btn);
                    yPos += iconSize + spacing;
                }
            }

            Button btnAdd = CreateAddButton();
            btnAdd.Location = new Point((64 - iconSize) / 2, yPos);
            pnlContainer.Controls.Add(btnAdd);
        }

        private Button CreateGroupButton(ShortcutGroup group, int index)
        {
            Button btn = new Button();
            btn.Size = new Size(48, 48);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Color.FromArgb(45, 45, 48);
            btn.Tag = group;

            Image img = null;
            if (group.Paths != null && group.Paths.Count > 0)
            {
                try
                {
                    Icon ico = Icon.ExtractAssociatedIcon(group.Paths[0]);
                    if (ico != null)
                    {
                        Bitmap bmp = new Bitmap(ico.ToBitmap(), new Size(32, 32));
                        img = bmp;
                    }
                }
                catch (Exception)
                {
                }
            }
            if (img == null)
            {
                try
                {
                    Bitmap bmp = new Bitmap(SystemIcons.Application.ToBitmap(), new Size(32, 32));
                    img = bmp;
                }
                catch (Exception)
                {
                }
            }
            btn.Image = img;

            if (group.Paths != null && group.Paths.Count > 1)
            {
                btn.Text = group.Paths.Count.ToString();
                btn.TextAlign = ContentAlignment.BottomRight;
                btn.Font = new Font("Arial", 8f, FontStyle.Bold);
                btn.ForeColor = Color.White;
            }

            string tipText = group.Name;
            if (group.Paths != null)
            {
                for (int j = 0; j < group.Paths.Count; j++)
                {
                    tipText += "\n" + Path.GetFileName(group.Paths[j]);
                }
            }
            toolTip.SetToolTip(btn, tipText);

            btn.MouseEnter += OnItemMouseEnter;
            btn.MouseLeave += OnItemMouseLeave;
            btn.Click += OnGroupButtonClick;
            btn.MouseUp += OnGroupButtonMouseUp;

            return btn;
        }

        private Button CreateAddButton()
        {
            Button btn = new Button();
            btn.Size = new Size(48, 48);
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = Color.FromArgb(45, 45, 48);
            btn.Text = "+";
            btn.Font = new Font("Arial", 18f, FontStyle.Regular);
            btn.ForeColor = Color.FromArgb(180, 180, 185);
            toolTip.SetToolTip(btn, "新增程式群組");

            btn.MouseEnter += OnItemMouseEnter;
            btn.MouseLeave += OnItemMouseLeave;
            btn.Click += OnAddButtonClick;

            return btn;
        }

        private void OnItemMouseEnter(object sender, EventArgs e)
        {
            Button b = sender as Button;
            if (b != null)
            {
                b.BackColor = Color.FromArgb(62, 62, 66);
            }
        }

        private void OnItemMouseLeave(object sender, EventArgs e)
        {
            Button b = sender as Button;
            if (b != null)
            {
                b.BackColor = Color.FromArgb(45, 45, 48);
            }
        }

        private void OnGroupButtonClick(object sender, EventArgs e)
        {
            // Left click or direct click: launch all
            Button b = sender as Button;
            if (b != null)
            {
                ShortcutGroup g = b.Tag as ShortcutGroup;
                if (g != null)
                {
                    LaunchGroup(g);
                }
            }
        }

        private void OnGroupButtonMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                Button b = sender as Button;
                if (b != null)
                {
                    ShortcutGroup g = b.Tag as ShortcutGroup;
                    if (g != null)
                    {
                        ContextMenuStrip cms = new ContextMenuStrip();
                        cms.Items.Add("開啟全部", null, delegate { LaunchGroup(g); });
                        cms.Items.Add("編輯", null, delegate { EditGroup(g); });
                        if (g.Paths != null && g.Paths.Count > 0)
                        {
                            string firstPath = g.Paths[0];
                            cms.Items.Add("開啟檔案位置", null, delegate { OpenFileLocation(firstPath); });
                        }
                        cms.Items.Add("移除", null, delegate { RemoveGroup(g); });
                        cms.Show(b, e.Location);
                    }
                }
            }
        }

        private void LaunchGroup(ShortcutGroup g)
        {
            List<string> errors = new List<string>();
            if (g.Paths != null)
            {
                for (int i = 0; i < g.Paths.Count; i++)
                {
                    try
                    {
                        Process.Start(g.Paths[i]);
                    }
                    catch (Exception ex)
                    {
                        errors.Add(Path.GetFileName(g.Paths[i]) + ": " + ex.Message);
                    }
                }
            }
            if (errors.Count > 0)
            {
                MessageBox.Show("部分程式無法啟動：\n" + string.Join("\n", errors.ToArray()), "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void EditGroup(ShortcutGroup g)
        {
            GroupEditForm form = new GroupEditForm(g, delegate { RebuildUI(); Reposition(); }, settings);
            form.ShowDialog(this);
        }

        private void OpenFileLocation(string path)
        {
            try
            {
                Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show("無法開啟檔案位置：" + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void RemoveGroup(ShortcutGroup g)
        {
            if (settings.Groups != null)
            {
                settings.Groups.Remove(g);
                settings.Save();
                RebuildUI();
                Reposition();
            }
        }

        private void OnAddButtonClick(object sender, EventArgs e)
        {
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Multiselect = true;
            ofd.Filter = "所有檔案 (*.*)|*.*";
            if (ofd.ShowDialog() == DialogResult.OK && ofd.FileNames.Length > 0)
            {
                AddPathsAsGroup(new List<string>(ofd.FileNames));
            }
        }

        private void OnPanelDragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effect = DragDropEffects.Copy;
            }
            else
            {
                e.Effect = DragDropEffects.None;
            }
        }

        private void OnPanelDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0)
                {
                    AddPathsAsGroup(new List<string>(files));
                }
            }
        }

        private void AddPathsAsGroup(List<string> paths)
        {
            if (paths.Count == 0) return;

            if (paths.Count == 1)
            {
                string singlePath = paths[0];
                // check duplicate single path
                if (settings.Groups != null)
                {
                    bool exists = false;
                    for (int i = 0; i < settings.Groups.Count; i++)
                    {
                        if (settings.Groups[i].Paths != null && settings.Groups[i].Paths.Count == 1 &&
                            string.Compare(settings.Groups[i].Paths[0], singlePath, StringComparison.OrdinalIgnoreCase) == 0)
                        {
                            exists = true;
                            break;
                        }
                    }
                    if (exists) return;
                }
            }

            ShortcutGroup newGroup = new ShortcutGroup();
            if (paths.Count == 1)
            {
                newGroup.Name = Path.GetFileNameWithoutExtension(paths[0]);
                newGroup.Paths = new List<string> { paths[0] };
            }
            else
            {
                newGroup.Name = Path.GetFileNameWithoutExtension(paths[0]) + " 等" + paths.Count.ToString() + "個";
                newGroup.Paths = new List<string>(paths);
            }

            if (settings.Groups == null)
            {
                settings.Groups = new List<ShortcutGroup>();
            }
            settings.Groups.Add(newGroup);
            settings.Save();
            RebuildUI();
            Reposition();
        }
    }

    public class SettingsForm : Form
    {
        private Settings settings;
        private Action onSaved;

        private TextBox txtSummon;
        private TextBox txtBlackout;
        private TextBox txtMute;
        private TextBox txtDock;
        private TextBox txtFocus;

        private TrackBar tbOpacity;
        private Label lblOpacityVal;
        private RadioButton rbLeft;
        private RadioButton rbRight;
        private ComboBox cmbMonitor;

        private CheckBox chkChimeEnable;
        private RadioButton rbChimeHourly;
        private RadioButton rbChimeHalf;
        private CheckBox chkChimeAllDay;
        private DateTimePicker dtpChimeStart;
        private DateTimePicker dtpChimeEnd;
        private Label lblChimeSound;
        private TrackBar tbChimeVol;
        private Label lblChimeVolVal;
        private string tempChimeSoundPath;

        private CheckBox chkFocusBlackout;
        private CheckBox chkFocusMuteOthers;
        private CheckBox chkFocusPauseChime;
        private CheckBox chkFocusHideDock;
        private CheckBox chkFocusLaunchPrograms;
        private NumericUpDown numFocusMinutes;
        private CheckBox chkFocusAutoExit;
        private ListBox lstWhitelist;
        private TextBox txtWhitelistAdd;
        private ListBox lstFocusLaunch;

        private uint modSummon, vkSummon;
        private uint modBlackout, vkBlackout;
        private uint modMute, vkMute;
        private uint modDock, vkDock;
        private uint modFocus, vkFocus;

        public SettingsForm(Settings s, Action onSaved)
        {
            settings = s;
            this.onSaved = onSaved;

            Text = "DeskConsole 設定";
            Size = new Size(520, 640);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            BackColor = Color.FromArgb(30, 30, 34);
            ForeColor = Color.White;

            TabControl tabControl = new TabControl();
            tabControl.Location = new Point(12, 12);
            tabControl.Size = new Size(480, 530);
            tabControl.BackColor = Color.FromArgb(30, 30, 34);
            tabControl.ForeColor = Color.Black;

            TabPage tpGeneral = new TabPage("一般");
            tpGeneral.BackColor = Color.FromArgb(37, 37, 38);
            tpGeneral.ForeColor = Color.White;
            BuildGeneralTab(tpGeneral);
            tabControl.TabPages.Add(tpGeneral);

            TabPage tpChime = new TabPage("報時");
            tpChime.BackColor = Color.FromArgb(37, 37, 38);
            tpChime.ForeColor = Color.White;
            BuildChimeTab(tpChime);
            tabControl.TabPages.Add(tpChime);

            TabPage tpFocus = new TabPage("專注模式");
            tpFocus.BackColor = Color.FromArgb(37, 37, 38);
            tpFocus.ForeColor = Color.White;
            BuildFocusTab(tpFocus);
            tabControl.TabPages.Add(tpFocus);

            Controls.Add(tabControl);

            Button btnSave = new Button();
            btnSave.Text = "儲存";
            btnSave.Location = new Point(312, 555);
            btnSave.Size = new Size(85, 30);
            btnSave.BackColor = Color.FromArgb(0, 122, 204);
            btnSave.ForeColor = Color.White;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.Click += OnSaveClick;
            Controls.Add(btnSave);

            Button btnCancel = new Button();
            btnCancel.Text = "取消";
            btnCancel.Location = new Point(407, 555);
            btnCancel.Size = new Size(85, 30);
            btnCancel.BackColor = Color.FromArgb(51, 51, 55);
            btnCancel.ForeColor = Color.White;
            btnCancel.FlatStyle = FlatStyle.Flat;
            btnCancel.Click += delegate { Close(); };
            Controls.Add(btnCancel);

            LoadValues();
        }

        private TextBox CreateHotkeyRow(TabPage tp, string labelText, int y, out uint modOut, out uint vkOut)
        {
            uint m = 0, v = 0;
            modOut = 0;
            vkOut = 0;

            Label lbl = new Label();
            lbl.Text = labelText;
            lbl.Location = new Point(15, y);
            lbl.AutoSize = true;
            lbl.ForeColor = Color.White;
            tp.Controls.Add(lbl);

            TextBox txt = new TextBox();
            txt.Location = new Point(150, y - 2);
            txt.Size = new Size(180, 23);
            txt.ReadOnly = true;
            txt.BackColor = Color.FromArgb(45, 45, 48);
            txt.ForeColor = Color.White;
            txt.KeyDown += delegate(object sender, KeyEventArgs e) {
                e.SuppressKeyPress = true;
                Keys keyData = e.KeyData;
                if (keyData == Keys.ControlKey || keyData == Keys.Menu || keyData == Keys.ShiftKey || keyData == Keys.LWin || keyData == Keys.RWin)
                    return;
                txt.Text = HotkeyHelper.Format(keyData);
                if (HotkeyHelper.TryParse(txt.Text, out m, out v))
                {
                    if (txt == txtSummon) { modSummon = m; vkSummon = v; }
                    else if (txt == txtBlackout) { modBlackout = m; vkBlackout = v; }
                    else if (txt == txtMute) { modMute = m; vkMute = v; }
                    else if (txt == txtDock) { modDock = m; vkDock = v; }
                    else if (txt == txtFocus) { modFocus = m; vkFocus = v; }
                }
            };
            tp.Controls.Add(txt);
            return txt;
        }

        private void BuildGeneralTab(TabPage tp)
        {
            int y = 15;
            txtSummon = CreateHotkeyRow(tp, "呼叫主控台：", y, out modSummon, out vkSummon); y += 35;
            txtBlackout = CreateHotkeyRow(tp, "黑屏切換：", y, out modBlackout, out vkBlackout); y += 35;
            txtMute = CreateHotkeyRow(tp, "主音量靜音：", y, out modMute, out vkMute); y += 35;
            txtDock = CreateHotkeyRow(tp, "Dock 開關：", y, out modDock, out vkDock); y += 35;
            txtFocus = CreateHotkeyRow(tp, "專注模式：", y, out modFocus, out vkFocus); y += 30;

            Label lblHint = new Label();
            lblHint.Text = "提示：點選欄位後直接按下想要的組合鍵";
            lblHint.Location = new Point(15, y);
            lblHint.AutoSize = true;
            lblHint.ForeColor = Color.FromArgb(160, 160, 165);
            tp.Controls.Add(lblHint);
            y += 35;

            Label lblOp = new Label();
            lblOp.Text = "視窗不透明度：";
            lblOp.Location = new Point(15, y);
            lblOp.AutoSize = true;
            lblOp.ForeColor = Color.White;
            tp.Controls.Add(lblOp);

            tbOpacity = new TrackBar();
            tbOpacity.Location = new Point(150, y - 3);
            tbOpacity.Size = new Size(250, 45);
            tbOpacity.Minimum = 30;
            tbOpacity.Maximum = 100;
            tbOpacity.TickFrequency = 10;
            tbOpacity.Scroll += delegate { lblOpacityVal.Text = tbOpacity.Value.ToString() + "%"; };
            tp.Controls.Add(tbOpacity);

            lblOpacityVal = new Label();
            lblOpacityVal.Location = new Point(410, y);
            lblOpacityVal.Size = new Size(50, 20);
            lblOpacityVal.ForeColor = Color.White;
            tp.Controls.Add(lblOpacityVal);
            y += 50;

            Label lblSide = new Label();
            lblSide.Text = "Dock 位置：";
            lblSide.Location = new Point(15, y);
            lblSide.AutoSize = true;
            lblSide.ForeColor = Color.White;
            tp.Controls.Add(lblSide);

            rbLeft = new RadioButton();
            rbLeft.Text = "左側";
            rbLeft.Location = new Point(150, y);
            rbLeft.Size = new Size(80, 23);
            rbLeft.ForeColor = Color.White;
            tp.Controls.Add(rbLeft);

            rbRight = new RadioButton();
            rbRight.Text = "右側";
            rbRight.Location = new Point(240, y);
            rbRight.Size = new Size(80, 23);
            rbRight.ForeColor = Color.White;
            tp.Controls.Add(rbRight);
            y += 35;

            Label lblMon = new Label();
            lblMon.Text = "黑屏目標螢幕：";
            lblMon.Location = new Point(15, y);
            lblMon.AutoSize = true;
            lblMon.ForeColor = Color.White;
            tp.Controls.Add(lblMon);

            cmbMonitor = new ComboBox();
            cmbMonitor.Location = new Point(150, y - 2);
            cmbMonitor.Size = new Size(300, 23);
            cmbMonitor.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbMonitor.BackColor = Color.FromArgb(45, 45, 48);
            cmbMonitor.ForeColor = Color.White;
            cmbMonitor.Items.Add("自動（避開全螢幕程式所在的螢幕）");
            for (int i = 0; i < Screen.AllScreens.Length; i++)
            {
                Screen scr = Screen.AllScreens[i];
                string sText = "螢幕 " + (i + 1).ToString() + "：" + scr.Bounds.Width.ToString() + "x" + scr.Bounds.Height.ToString();
                if (scr.Primary) sText += "（主螢幕）";
                cmbMonitor.Items.Add(sText);
            }
            tp.Controls.Add(cmbMonitor);
        }

        private void BuildChimeTab(TabPage tp)
        {
            int y = 20;
            chkChimeEnable = new CheckBox();
            chkChimeEnable.Text = "啟用整點/半點報時";
            chkChimeEnable.Location = new Point(20, y);
            chkChimeEnable.AutoSize = true;
            chkChimeEnable.ForeColor = Color.White;
            tp.Controls.Add(chkChimeEnable);
            y += 35;

            rbChimeHourly = new RadioButton();
            rbChimeHourly.Text = "僅整點報時";
            rbChimeHourly.Location = new Point(40, y);
            rbChimeHourly.AutoSize = true;
            rbChimeHourly.ForeColor = Color.White;
            tp.Controls.Add(rbChimeHourly);

            rbChimeHalf = new RadioButton();
            rbChimeHalf.Text = "整點 + 半點報時";
            rbChimeHalf.Location = new Point(160, y);
            rbChimeHalf.AutoSize = true;
            rbChimeHalf.ForeColor = Color.White;
            tp.Controls.Add(rbChimeHalf);
            y += 35;

            chkChimeAllDay = new CheckBox();
            chkChimeAllDay.Text = "全天 24 小時報時";
            chkChimeAllDay.Location = new Point(20, y);
            chkChimeAllDay.AutoSize = true;
            chkChimeAllDay.ForeColor = Color.White;
            chkChimeAllDay.CheckedChanged += delegate {
                bool en = !chkChimeAllDay.Checked;
                dtpChimeStart.Enabled = en;
                dtpChimeEnd.Enabled = en;
            };
            tp.Controls.Add(chkChimeAllDay);
            y += 35;

            Label lblTimeRange = new Label();
            lblTimeRange.Text = "報時時段：";
            lblTimeRange.Location = new Point(20, y);
            lblTimeRange.AutoSize = true;
            lblTimeRange.ForeColor = Color.White;
            tp.Controls.Add(lblTimeRange);

            dtpChimeStart = new DateTimePicker();
            dtpChimeStart.Format = DateTimePickerFormat.Custom;
            dtpChimeStart.CustomFormat = "HH:mm";
            dtpChimeStart.ShowUpDown = true;
            dtpChimeStart.Location = new Point(100, y - 2);
            dtpChimeStart.Size = new Size(80, 23);
            tp.Controls.Add(dtpChimeStart);

            Label lblTo = new Label();
            lblTo.Text = "至";
            lblTo.Location = new Point(190, y);
            lblTo.AutoSize = true;
            lblTo.ForeColor = Color.White;
            tp.Controls.Add(lblTo);

            dtpChimeEnd = new DateTimePicker();
            dtpChimeEnd.Format = DateTimePickerFormat.Custom;
            dtpChimeEnd.CustomFormat = "HH:mm";
            dtpChimeEnd.ShowUpDown = true;
            dtpChimeEnd.Location = new Point(220, y - 2);
            dtpChimeEnd.Size = new Size(80, 23);
            tp.Controls.Add(dtpChimeEnd);
            y += 45;

            Label lblSoundTitle = new Label();
            lblSoundTitle.Text = "提示音效：";
            lblSoundTitle.Location = new Point(20, y);
            lblSoundTitle.AutoSize = true;
            lblSoundTitle.ForeColor = Color.White;
            tp.Controls.Add(lblSoundTitle);

            lblChimeSound = new Label();
            lblChimeSound.Text = "預設鈴聲";
            lblChimeSound.Location = new Point(100, y);
            lblChimeSound.Size = new Size(350, 20);
            lblChimeSound.ForeColor = Color.FromArgb(200, 200, 205);
            tp.Controls.Add(lblChimeSound);
            y += 30;

            Button btnSelectSound = new Button();
            btnSelectSound.Text = "選擇音效檔";
            btnSelectSound.Location = new Point(100, y);
            btnSelectSound.Size = new Size(95, 28);
            btnSelectSound.BackColor = Color.FromArgb(51, 51, 55);
            btnSelectSound.ForeColor = Color.White;
            btnSelectSound.FlatStyle = FlatStyle.Flat;
            btnSelectSound.Click += delegate {
                OpenFileDialog ofd = new OpenFileDialog();
                ofd.Filter = "音訊檔案 (*.wav;*.mp3;*.wma;*.m4a)|*.wav;*.mp3;*.wma;*.m4a|所有檔案 (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    tempChimeSoundPath = ofd.FileName;
                    lblChimeSound.Text = Path.GetFileName(tempChimeSoundPath);
                }
            };
            tp.Controls.Add(btnSelectSound);

            Button btnDefaultSound = new Button();
            btnDefaultSound.Text = "使用預設鈴聲";
            btnDefaultSound.Location = new Point(205, y);
            btnDefaultSound.Size = new Size(105, 28);
            btnDefaultSound.BackColor = Color.FromArgb(51, 51, 55);
            btnDefaultSound.ForeColor = Color.White;
            btnDefaultSound.FlatStyle = FlatStyle.Flat;
            btnDefaultSound.Click += delegate {
                tempChimeSoundPath = "";
                lblChimeSound.Text = "預設鈴聲";
            };
            tp.Controls.Add(btnDefaultSound);

            Button btnPreview = new Button();
            btnPreview.Text = "試聽";
            btnPreview.Location = new Point(320, y);
            btnPreview.Size = new Size(65, 28);
            btnPreview.BackColor = Color.FromArgb(51, 51, 55);
            btnPreview.ForeColor = Color.White;
            btnPreview.FlatStyle = FlatStyle.Flat;
            btnPreview.Click += delegate {
                Settings tempS = new Settings();
                PopulateSettingsObject(tempS);
                tempS.ChimeSoundPath = tempChimeSoundPath;
                ChimeEngine engine = new ChimeEngine(tempS);
                engine.PlayPreview();
            };
            tp.Controls.Add(btnPreview);
            y += 45;

            Label lblVol = new Label();
            lblVol.Text = "報時音量：";
            lblVol.Location = new Point(20, y);
            lblVol.AutoSize = true;
            lblVol.ForeColor = Color.White;
            tp.Controls.Add(lblVol);

            tbChimeVol = new TrackBar();
            tbChimeVol.Location = new Point(100, y - 3);
            tbChimeVol.Size = new Size(250, 45);
            tbChimeVol.Minimum = 0;
            tbChimeVol.Maximum = 100;
            tbChimeVol.TickFrequency = 10;
            tbChimeVol.Scroll += delegate { lblChimeVolVal.Text = tbChimeVol.Value.ToString() + "%"; };
            tp.Controls.Add(tbChimeVol);

            lblChimeVolVal = new Label();
            lblChimeVolVal.Location = new Point(360, y);
            lblChimeVolVal.Size = new Size(50, 20);
            lblChimeVolVal.ForeColor = Color.White;
            tp.Controls.Add(lblChimeVolVal);
        }

        private void BuildFocusTab(TabPage tp)
        {
            int y = 15;
            chkFocusBlackout = new CheckBox();
            chkFocusBlackout.Text = "黑屏其他螢幕";
            chkFocusBlackout.Location = new Point(20, y);
            chkFocusBlackout.AutoSize = true;
            chkFocusBlackout.ForeColor = Color.White;
            tp.Controls.Add(chkFocusBlackout);

            chkFocusMuteOthers = new CheckBox();
            chkFocusMuteOthers.Text = "靜音白名單以外的程式";
            chkFocusMuteOthers.Location = new Point(180, y);
            chkFocusMuteOthers.AutoSize = true;
            chkFocusMuteOthers.ForeColor = Color.White;
            tp.Controls.Add(chkFocusMuteOthers);
            y += 30;

            chkFocusPauseChime = new CheckBox();
            chkFocusPauseChime.Text = "暫停報時";
            chkFocusPauseChime.Location = new Point(20, y);
            chkFocusPauseChime.AutoSize = true;
            chkFocusPauseChime.ForeColor = Color.White;
            tp.Controls.Add(chkFocusPauseChime);

            chkFocusHideDock = new CheckBox();
            chkFocusHideDock.Text = "隱藏 Dock";
            chkFocusHideDock.Location = new Point(180, y);
            chkFocusHideDock.AutoSize = true;
            chkFocusHideDock.ForeColor = Color.White;
            tp.Controls.Add(chkFocusHideDock);
            y += 30;

            chkFocusLaunchPrograms = new CheckBox();
            chkFocusLaunchPrograms.Text = "開始時啟動指定程式";
            chkFocusLaunchPrograms.Location = new Point(20, y);
            chkFocusLaunchPrograms.AutoSize = true;
            chkFocusLaunchPrograms.ForeColor = Color.White;
            tp.Controls.Add(chkFocusLaunchPrograms);
            y += 35;

            Label lblDur = new Label();
            lblDur.Text = "專注持續時間：";
            lblDur.Location = new Point(20, y);
            lblDur.AutoSize = true;
            lblDur.ForeColor = Color.White;
            tp.Controls.Add(lblDur);

            numFocusMinutes = new NumericUpDown();
            numFocusMinutes.Location = new Point(130, y - 2);
            numFocusMinutes.Size = new Size(70, 23);
            numFocusMinutes.Minimum = 0;
            numFocusMinutes.Maximum = 600;
            numFocusMinutes.BackColor = Color.FromArgb(45, 45, 48);
            numFocusMinutes.ForeColor = Color.White;
            tp.Controls.Add(numFocusMinutes);

            Label lblMinUnit = new Label();
            lblMinUnit.Text = "分鐘 (0=不限時)";
            lblMinUnit.Location = new Point(210, y);
            lblMinUnit.AutoSize = true;
            lblMinUnit.ForeColor = Color.White;
            tp.Controls.Add(lblMinUnit);

            chkFocusAutoExit = new CheckBox();
            chkFocusAutoExit.Text = "時間到自動結束專注";
            chkFocusAutoExit.Location = new Point(320, y);
            chkFocusAutoExit.AutoSize = true;
            chkFocusAutoExit.ForeColor = Color.White;
            tp.Controls.Add(chkFocusAutoExit);
            y += 35;

            Label lblWLTitle = new Label();
            lblWLTitle.Text = "音效白名單 (行程名稱)：";
            lblWLTitle.Location = new Point(20, y);
            lblWLTitle.AutoSize = true;
            lblWLTitle.ForeColor = Color.White;
            tp.Controls.Add(lblWLTitle);

            Label lblLPTitle = new Label();
            lblLPTitle.Text = "專注啟動程式：";
            lblLPTitle.Location = new Point(250, y);
            lblLPTitle.AutoSize = true;
            lblLPTitle.ForeColor = Color.White;
            tp.Controls.Add(lblLPTitle);
            y += 20;

            lstWhitelist = new ListBox();
            lstWhitelist.Location = new Point(20, y);
            lstWhitelist.Size = new Size(210, 80);
            lstWhitelist.BackColor = Color.FromArgb(45, 45, 48);
            lstWhitelist.ForeColor = Color.White;
            tp.Controls.Add(lstWhitelist);

            lstFocusLaunch = new ListBox();
            lstFocusLaunch.Location = new Point(250, y);
            lstFocusLaunch.Size = new Size(210, 80);
            lstFocusLaunch.BackColor = Color.FromArgb(45, 45, 48);
            lstFocusLaunch.ForeColor = Color.White;
            tp.Controls.Add(lstFocusLaunch);
            y += 85;

            txtWhitelistAdd = new TextBox();
            txtWhitelistAdd.Location = new Point(20, y);
            txtWhitelistAdd.Size = new Size(130, 23);
            txtWhitelistAdd.BackColor = Color.FromArgb(45, 45, 48);
            txtWhitelistAdd.ForeColor = Color.White;
            tp.Controls.Add(txtWhitelistAdd);

            Button btnAddWL = new Button();
            btnAddWL.Text = "新增";
            btnAddWL.Location = new Point(155, y - 1);
            btnAddWL.Size = new Size(75, 26);
            btnAddWL.BackColor = Color.FromArgb(51, 51, 55);
            btnAddWL.ForeColor = Color.White;
            btnAddWL.FlatStyle = FlatStyle.Flat;
            btnAddWL.Click += delegate {
                string pName = txtWhitelistAdd.Text.Trim();
                if (!string.IsNullOrEmpty(pName) && !lstWhitelist.Items.Contains(pName))
                {
                    lstWhitelist.Items.Add(pName);
                    txtWhitelistAdd.Clear();
                }
            };
            tp.Controls.Add(btnAddWL);

            Button btnAddLP = new Button();
            btnAddLP.Text = "新增程式";
            btnAddLP.Location = new Point(250, y - 1);
            btnAddLP.Size = new Size(95, 26);
            btnAddLP.BackColor = Color.FromArgb(51, 51, 55);
            btnAddLP.ForeColor = Color.White;
            btnAddLP.FlatStyle = FlatStyle.Flat;
            btnAddLP.Click += delegate {
                OpenFileDialog ofd = new OpenFileDialog();
                ofd.Multiselect = true;
                ofd.Filter = "所有檔案 (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    for (int i = 0; i < ofd.FileNames.Length; i++)
                    {
                        if (!lstFocusLaunch.Items.Contains(ofd.FileNames[i]))
                        {
                            lstFocusLaunch.Items.Add(ofd.FileNames[i]);
                        }
                    }
                }
            };
            tp.Controls.Add(btnAddLP);

            Button btnRemLP = new Button();
            btnRemLP.Text = "移除";
            btnRemLP.Location = new Point(355, y - 1);
            btnRemLP.Size = new Size(75, 26);
            btnRemLP.BackColor = Color.FromArgb(51, 51, 55);
            btnRemLP.ForeColor = Color.White;
            btnRemLP.FlatStyle = FlatStyle.Flat;
            btnRemLP.Click += delegate {
                if (lstFocusLaunch.SelectedIndex >= 0)
                {
                    lstFocusLaunch.Items.RemoveAt(lstFocusLaunch.SelectedIndex);
                }
            };
            tp.Controls.Add(btnRemLP);
            y += 30;

            Button btnRemWL = new Button();
            btnRemWL.Text = "移除選取白名單";
            btnRemWL.Location = new Point(20, y);
            btnRemWL.Size = new Size(130, 26);
            btnRemWL.BackColor = Color.FromArgb(51, 51, 55);
            btnRemWL.ForeColor = Color.White;
            btnRemWL.FlatStyle = FlatStyle.Flat;
            btnRemWL.Click += delegate {
                if (lstWhitelist.SelectedIndex >= 0)
                {
                    lstWhitelist.Items.RemoveAt(lstWhitelist.SelectedIndex);
                }
            };
            tp.Controls.Add(btnRemWL);
        }

        private void LoadValues()
        {
            txtSummon.Text = settings.HotkeySummon;
            HotkeyHelper.TryParse(settings.HotkeySummon, out modSummon, out vkSummon);

            txtBlackout.Text = settings.HotkeyBlackout;
            HotkeyHelper.TryParse(settings.HotkeyBlackout, out modBlackout, out vkBlackout);

            txtMute.Text = settings.HotkeyMute;
            HotkeyHelper.TryParse(settings.HotkeyMute, out modMute, out vkMute);

            txtDock.Text = settings.HotkeyDock;
            HotkeyHelper.TryParse(settings.HotkeyDock, out modDock, out vkDock);

            txtFocus.Text = settings.HotkeyFocus;
            HotkeyHelper.TryParse(settings.HotkeyFocus, out modFocus, out vkFocus);

            int op = (int)(settings.Opacity * 100.0);
            if (op < 30) op = 30;
            if (op > 100) op = 100;
            tbOpacity.Value = op;
            lblOpacityVal.Text = op.ToString() + "%";

            if (string.Compare(settings.DockSide, "right", StringComparison.OrdinalIgnoreCase) == 0)
            {
                rbLeft.Checked = false;
                rbRight.Checked = true;
            }
            else
            {
                rbRight.Checked = false;
                rbLeft.Checked = true;
            }

            if (settings.BlackoutMonitor >= 0 && settings.BlackoutMonitor < cmbMonitor.Items.Count)
            {
                cmbMonitor.SelectedIndex = settings.BlackoutMonitor + 1;
            }
            else
            {
                cmbMonitor.SelectedIndex = 0;
            }

            chkChimeEnable.Checked = settings.ChimeEnabled;
            if (settings.ChimeHalfHour) rbChimeHalf.Checked = true;
            else rbChimeHourly.Checked = true;
            chkChimeAllDay.Checked = settings.ChimeAllDay;

            DateTime parsedStart;
            if (DateTime.TryParse(settings.ChimeStart, out parsedStart))
            {
                dtpChimeStart.Value = parsedStart;
            }
            DateTime parsedEnd;
            if (DateTime.TryParse(settings.ChimeEnd, out parsedEnd))
            {
                dtpChimeEnd.Value = parsedEnd;
            }

            tempChimeSoundPath = settings.ChimeSoundPath;
            if (string.IsNullOrEmpty(tempChimeSoundPath))
            {
                lblChimeSound.Text = "預設鈴聲";
            }
            else
            {
                lblChimeSound.Text = Path.GetFileName(tempChimeSoundPath);
            }

            tbChimeVol.Value = settings.ChimeVolume;
            lblChimeVolVal.Text = settings.ChimeVolume.ToString() + "%";

            chkFocusBlackout.Checked = settings.FocusBlackout;
            chkFocusMuteOthers.Checked = settings.FocusMuteOthers;
            chkFocusPauseChime.Checked = settings.FocusPauseChime;
            chkFocusHideDock.Checked = settings.FocusHideDock;
            chkFocusLaunchPrograms.Checked = settings.FocusLaunchPaths != null && settings.FocusLaunchPaths.Count > 0;
            numFocusMinutes.Value = settings.FocusMinutes;
            chkFocusAutoExit.Checked = settings.FocusAutoExit;

            if (settings.FocusWhitelist != null)
            {
                for (int i = 0; i < settings.FocusWhitelist.Count; i++)
                {
                    lstWhitelist.Items.Add(settings.FocusWhitelist[i]);
                }
            }

            if (settings.FocusLaunchPaths != null)
            {
                for (int i = 0; i < settings.FocusLaunchPaths.Count; i++)
                {
                    lstFocusLaunch.Items.Add(settings.FocusLaunchPaths[i]);
                }
            }
        }

        private void PopulateSettingsObject(Settings s)
        {
            s.HotkeySummon = txtSummon.Text.Trim();
            s.HotkeyBlackout = txtBlackout.Text.Trim();
            s.HotkeyMute = txtMute.Text.Trim();
            s.HotkeyDock = txtDock.Text.Trim();
            s.HotkeyFocus = txtFocus.Text.Trim();

            s.Opacity = (double)tbOpacity.Value / 100.0;
            s.DockSide = rbRight.Checked ? "right" : "left";
            s.BlackoutMonitor = cmbMonitor.SelectedIndex - 1;

            s.ChimeEnabled = chkChimeEnable.Checked;
            s.ChimeHalfHour = rbChimeHalf.Checked;
            s.ChimeAllDay = chkChimeAllDay.Checked;
            s.ChimeStart = dtpChimeStart.Value.ToString("HH:mm");
            s.ChimeEnd = dtpChimeEnd.Value.ToString("HH:mm");
            s.ChimeSoundPath = tempChimeSoundPath;
            s.ChimeVolume = tbChimeVol.Value;

            s.FocusBlackout = chkFocusBlackout.Checked;
            s.FocusMuteOthers = chkFocusMuteOthers.Checked;
            s.FocusPauseChime = chkFocusPauseChime.Checked;
            s.FocusHideDock = chkFocusHideDock.Checked;
            s.FocusLaunchPrograms = chkFocusLaunchPrograms.Checked;
            s.FocusMinutes = (int)numFocusMinutes.Value;
            s.FocusAutoExit = chkFocusAutoExit.Checked;

            s.FocusWhitelist = new List<string>();
            for (int i = 0; i < lstWhitelist.Items.Count; i++)
            {
                s.FocusWhitelist.Add(lstWhitelist.Items[i].ToString());
            }

            s.FocusLaunchPaths = new List<string>();
            for (int i = 0; i < lstFocusLaunch.Items.Count; i++)
            {
                s.FocusLaunchPaths.Add(lstFocusLaunch.Items[i].ToString());
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtSummon.Text) || string.IsNullOrEmpty(txtBlackout.Text) ||
                string.IsNullOrEmpty(txtMute.Text) || string.IsNullOrEmpty(txtDock.Text) || string.IsNullOrEmpty(txtFocus.Text))
            {
                MessageBox.Show("所有快捷鍵欄位皆不可為空。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> keys = new List<string> { txtSummon.Text, txtBlackout.Text, txtMute.Text, txtDock.Text, txtFocus.Text };
            for (int i = 0; i < keys.Count; i++)
            {
                for (int j = i + 1; j < keys.Count; j++)
                {
                    if (string.Compare(keys[i], keys[j], StringComparison.OrdinalIgnoreCase) == 0)
                    {
                        MessageBox.Show("快捷鍵不可重複設定。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
            }

            PopulateSettingsObject(settings);
            settings.Save();

            if (onSaved != null)
            {
                onSaved();
            }
            Close();
        }
    }

public class ChimeEngine
{
    private Settings settings;
    private string lastChimedKey;
    private SoundPlayer currentPlayer;
    private MemoryStream currentStream;

    [DllImport("winmm.dll", CharSet = CharSet.Auto)]
    private static extern int mciSendString(string command, IntPtr stringReturn, int returnLength, IntPtr hwndCallback);

    public ChimeEngine(Settings s)
    {
        this.settings = s;
        this.lastChimedKey = string.Empty;
    }

    public void Check(DateTime now, bool paused)
    {
        if (this.settings == null)
        {
            return;
        }
        if (!this.settings.ChimeEnabled)
        {
            return;
        }
        if (paused)
        {
            return;
        }

        int minute = now.Minute;
        int targetMinute = -1;
        if (minute == 0)
        {
            targetMinute = 0;
        }
        else if (this.settings.ChimeHalfHour && minute == 30)
        {
            targetMinute = 30;
        }

        if (targetMinute == -1)
        {
            return;
        }

        if (now.Second >= 3)
        {
            return;
        }

        if (!this.IsWithinPeriod(now))
        {
            return;
        }

        string key = now.ToString("yyyyMMddHH") + targetMinute.ToString("00");
        if (this.lastChimedKey == key)
        {
            return;
        }

        this.lastChimedKey = key;
        this.Play();
    }

    public bool IsWithinPeriod(DateTime dt)
    {
        if (this.settings == null)
        {
            return false;
        }
        if (this.settings.ChimeAllDay)
        {
            return true;
        }

        TimeSpan start;
        TimeSpan end;
        bool parseStart = TimeSpan.TryParse(this.settings.ChimeStart, out start);
        bool parseEnd = TimeSpan.TryParse(this.settings.ChimeEnd, out end);

        if (!parseStart || !parseEnd)
        {
            return true;
        }

        TimeSpan cur = dt.TimeOfDay;

        if (start == end)
        {
            return true;
        }

        if (start < end)
        {
            return cur >= start && cur <= end;
        }
        else
        {
            return cur >= start || cur <= end;
        }
    }

    public void PlayPreview()
    {
        this.Play();
    }

    public void PlayGentleAlert()
    {
        try
        {
            int vol = 80;
            if (this.settings != null)
            {
                vol = this.settings.ChimeVolume;
            }
            byte[] data = this.GenerateBellWavData(vol);
            if (data != null)
            {
                if (this.currentPlayer != null)
                {
                    this.currentPlayer.Stop();
                    this.currentPlayer.Dispose();
                    this.currentPlayer = null;
                }
                if (this.currentStream != null)
                {
                    this.currentStream.Dispose();
                    this.currentStream = null;
                }

                this.currentStream = new MemoryStream(data);
                this.currentPlayer = new SoundPlayer(this.currentStream);
                this.currentPlayer.Play();
            }
        }
        catch
        {
        }
    }

    private void Play()
    {
        try
        {
            bool playedCustom = false;
            if (this.settings != null && !string.IsNullOrEmpty(this.settings.ChimeSoundPath))
            {
                string path = this.settings.ChimeSoundPath;
                if (File.Exists(path))
                {
                    try
                    {
                        string ext = Path.GetExtension(path).ToLower();
                        string typeName = "mpegvideo";
                        if (ext == ".wav")
                        {
                            typeName = "waveaudio";
                        }

                        string openCmd = string.Format("open \"{0}\" type {1} alias DeskConsoleMedia", path, typeName);
                        int openRes = mciSendString(openCmd, IntPtr.Zero, 0, IntPtr.Zero);
                        if (openRes == 0)
                        {
                            int vol = 0;
                            if (this.settings != null)
                            {
                                vol = this.settings.ChimeVolume * 10;
                            }
                            if (vol < 0) vol = 0;
                            if (vol > 1000) vol = 1000;

                            string setVolCmd = string.Format("setaudio DeskConsoleMedia volume to {0}", vol);
                            mciSendString(setVolCmd, IntPtr.Zero, 0, IntPtr.Zero);

                            string playCmd = "play DeskConsoleMedia from 0";
                            mciSendString(playCmd, IntPtr.Zero, 0, IntPtr.Zero);

                            playedCustom = true;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (!playedCustom)
            {
                int vol = 100;
                if (this.settings != null)
                {
                    vol = this.settings.ChimeVolume;
                }
                byte[] data = this.GenerateBellWavData(vol);
                if (data != null)
                {
                    if (this.currentPlayer != null)
                    {
                        this.currentPlayer.Stop();
                        this.currentPlayer.Dispose();
                        this.currentPlayer = null;
                    }
                    if (this.currentStream != null)
                    {
                        this.currentStream.Dispose();
                        this.currentStream = null;
                    }

                    this.currentStream = new MemoryStream(data);
                    this.currentPlayer = new SoundPlayer(this.currentStream);
                    this.currentPlayer.Play();
                }
            }
        }
        catch
        {
        }
    }

    private byte[] GenerateBellWavData(int volumePercent)
    {
        try
        {
            int sampleRate = 22050;
            short bitsPerSample = 16;
            short channels = 1;

            double duration1 = 0.25;
            double duration2 = 0.35;
            double pauseBetween = 0.05;

            int samples1 = (int)(sampleRate * duration1);
            int samplesPause = (int)(sampleRate * pauseBetween);
            int samples2 = (int)(sampleRate * duration2);

            int totalSamples = samples1 + samplesPause + samples2;
            int dataLen = totalSamples * (bitsPerSample / 8);
            int fileLen = 36 + dataLen;

            MemoryStream ms = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(ms);

            writer.Write(new char[] { 'R', 'I', 'F', 'F' });
            writer.Write(fileLen);
            writer.Write(new char[] { 'W', 'A', 'V', 'E' });
            writer.Write(new char[] { 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write(channels);
            writer.Write(sampleRate);
            writer.Write(sampleRate * channels * (bitsPerSample / 8));
            writer.Write((short)(channels * (bitsPerSample / 8)));
            writer.Write(bitsPerSample);

            writer.Write(new char[] { 'd', 'a', 't', 'a' });
            writer.Write(dataLen);

            double maxAmp = 32767.0 * (Math.Max(0, Math.Min(100, volumePercent)) / 100.0);
            double freq1 = 880.0;
            double freq2 = 1318.5;

            for (int i = 0; i < samples1; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-5.0 * t);
                double sample = Math.Sin(2.0 * Math.PI * freq1 * t) * env * maxAmp;
                short s = (short)Math.Max(-32768, Math.Min(32767, sample));
                writer.Write(s);
            }

            for (int i = 0; i < samplesPause; i++)
            {
                writer.Write((short)0);
            }

            for (int i = 0; i < samples2; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-4.0 * t);
                double sample = Math.Sin(2.0 * Math.PI * freq2 * t) * env * maxAmp;
                short s = (short)Math.Max(-32768, Math.Min(32767, sample));
                writer.Write(s);
            }

            writer.Flush();
            byte[] bytes = ms.ToArray();
            writer.Close();
            ms.Close();
            return bytes;
        }
        catch
        {
            return null;
        }
    }

    public string StatusText()
    {
        if (this.settings == null || !this.settings.ChimeEnabled)
        {
            return "報時：已停用";
        }

        DateTime checkTime = DateTime.Now.AddSeconds(-DateTime.Now.Second);
        checkTime = checkTime.AddMinutes(1);

        int maxMinutes = 60 * 48;
        for (int i = 0; i < maxMinutes; i++)
        {
            int m = checkTime.Minute;
            bool match = false;
            if (m == 0)
            {
                match = true;
            }
            else if (this.settings.ChimeHalfHour && m == 30)
            {
                match = true;
            }

            if (match && this.IsWithinPeriod(checkTime))
            {
                string datePrefix = "今天";
                DateTime today = DateTime.Today;
                if (checkTime.Date == today)
                {
                    datePrefix = "今天";
                }
                else if (checkTime.Date == today.AddDays(1))
                {
                    datePrefix = "明天";
                }
                else
                {
                    datePrefix = checkTime.ToString("MM/dd");
                }

                return string.Format("下次報時：{0} {1}", datePrefix, checkTime.ToString("HH:mm"));
            }

            checkTime = checkTime.AddMinutes(1);
        }

        return "報時：不在報時時段內";
    }
}
}
