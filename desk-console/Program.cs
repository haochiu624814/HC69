// DeskConsole - 主控台：系統資訊 / 音控台 / 螢幕黑屏 / Dock 快捷列 / 整點報時 / 專注模式
// MIT License, Copyright (c) 2026 HC69
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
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
    public int MiniX = -1;
    public int MiniY = -1;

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
                else if (key == "minix") int.TryParse(val, out MiniX);
                else if (key == "miniy") int.TryParse(val, out MiniY);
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
            if (Opacity < 0.2 || Opacity > 1.0 || double.IsNaN(Opacity)) Opacity = 0.88;
            if (ChimeVolume < 0) ChimeVolume = 0;
            if (ChimeVolume > 100) ChimeVolume = 100;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("設定檔讀取失敗，改用預設值", ex);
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
            lines.Add("miniX=" + MiniX);
            lines.Add("miniY=" + MiniY);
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

    public static class AppInfo
    {
        public const string Version = "1.3";
    }

    public static class ErrorLog
    {
        public
 static string LogPath()
        {
            try
            {
                string appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DeskConsole");
                if (!Directory.Exists(appDataDir))
                {
                    Directory.CreateDirectory(appDataDir);
                }
                return Path.Combine(appDataDir, "error.log");
            }
            catch
            {
                try
                {
                    string exeDir = AppDomain.CurrentDomain.BaseDirectory;
                    return Path.Combine(exeDir, "error.log");
                }
                catch
                {
                    return "error.log";
                }
            }
        }

        public static void Write(string context, Exception ex)
        {
            try
            {
                string path = LogPath();
                string logMessage = string.Format("[{0}] 情境: {1}{2}例外類型: {3}{2}訊息: {4}{2}堆疊追蹤:{2}{5}{2}{2}",
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    context,
                    Environment.NewLine,
                    ex != null ? ex.GetType().ToString() : "無",
                    ex != null ? ex.Message : "無",
                    ex != null ? ex.StackTrace : "無");

                File.AppendAllText(path, logMessage);
            }
            catch
            {
            }
        }

        public static void Stage(string stage)
        {
            try
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DeskConsole");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                File.AppendAllText(Path.Combine(dir, "startup.log"),
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " v" + AppInfo.Version + " " + stage + Environment.NewLine);
            }
            catch
            {
            }
        }

        public static void ShowFatal(string context, Exception ex)
        {
            try
            {
                Write(context, ex);
                string path = LogPath();
                string message = string.Format("應用程式發生嚴重錯誤。\n情境: {0}\n錯誤: {1}\n\n詳細記錄已儲存至:\n{2}",
                    context,
                    ex != null ? ex.Message : "未知錯誤",
                    path);
                MessageBox.Show(message, "DeskConsole 嚴重錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
            }
        }
    }

    public static class SingleInstance
    {
        private const string MutexName = "DeskConsole_SingleInstance_Mutex_7C3A91";
        private const string EventName = "DeskConsole_ShowConsole_Event_7C3A91";

        private static System.Threading.Mutex s_mutex;
        private static System.Threading.EventWaitHandle s_eventWaitHandle;
        private static System.Threading.Thread s_listenerThread;

        public static bool TryAcquire()
        {
            try
            {
                bool createdNew;
                s_mutex = new System.Threading.Mutex(true, MutexName, out createdNew);
                if (!createdNew)
                {
                    try
                    {
                        System.Threading.EventWaitHandle existingEvent = System.Threading.EventWaitHandle.OpenExisting(EventName);
                        existingEvent.Set();
                    }
                    catch
                    {
                        try
                        {
                            System.Threading.EventWaitHandle fallbackEvent = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, EventName);
                            fallbackEvent.Set();
                        }
                        catch
                        {
                        }
                    }
                    return false;
                }

                s_eventWaitHandle = new System.Threading.EventWaitHandle(false, System.Threading.EventResetMode.AutoReset, EventName);
                return true;
            }
            catch
            {
                return true;
            }
        }

        public static void StartListener(Action onSignal)
        {
            try
            {
                if (s_eventWaitHandle == null)
                {
                    return;
                }

                s_listenerThread = new System.Threading.Thread(new System.Threading.ThreadStart(delegate
                {
                    try
                    {
                        while (true)
                        {
                            if (s_eventWaitHandle == null)
                            {
                                break;
                            }
                            s_eventWaitHandle.WaitOne();
                            if (onSignal != null)
                            {
                                try
                                {
                                    onSignal();
                                }
                                catch
                                {
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }));

                s_listenerThread.IsBackground = true;
                s_listenerThread.Start();
            }
            catch
            {
            }
        }
    }

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        try
        {
            Application.ThreadException += delegate(object sender, System.Threading.ThreadExceptionEventArgs e)
            {
                ErrorLog.ShowFatal("UI 執行緒未處理例外", e.Exception);
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                ErrorLog.Write("未處理例外", e.ExceptionObject as Exception);
            };

            ErrorLog.Stage("啟動開始");
            if (!SingleInstance.TryAcquire())
            {
                // 已有執行中的實例：已送出訊號叫它顯示主控台，本程序直接結束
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

            ErrorLog.Stage("單一實例檢查通過，建立主視窗");
            MainForm mainForm = new MainForm(startTray);
            ErrorLog.Stage("主視窗建立完成，進入訊息迴圈");
            SingleInstance.StartListener(delegate { mainForm.ActivateFromSecondInstance(); });
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i] == null ? "" : args[i].ToLowerInvariant();
                    if (a.StartsWith("--page=") || a == "--mini" || a == "--settings")
                    {
                        string dbg = a;
                        mainForm.Shown += delegate { mainForm.DebugNavigate(dbg); };
                    }
                }
            }
            Application.Run(mainForm);
        }
        catch (Exception ex)
        {
            ErrorLog.ShowFatal("程式啟動失敗", ex);
        }
    }
}


public static class AppIcon
{
    private static Icon cached;

    public static Icon Get()
    {
        if (cached != null)
        {
            return cached;
        }

        try
        {
            using (var bmp = new Bitmap(64, 64))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;

                    using (var bgBrush = new SolidBrush(Color.FromArgb(20, 21, 28)))
                    {
                        using (var path = new GraphicsPath())
                        {
                            var rect = new Rectangle(0, 0, 64, 64);
                            int radius = 12;
                            path.AddArc(rect.X, rect.Y, radius, radius, 180, 90);
                            path.AddArc(rect.Right - radius, rect.Y, radius, radius, 270, 90);
                            path.AddArc(rect.Right - radius, rect.Bottom - radius, radius, radius, 0, 90);
                            path.AddArc(rect.X, rect.Bottom - radius, radius, radius, 90, 90);
                            path.CloseFigure();
                            g.FillPath(bgBrush, path);
                        }
                    }

                    using (var pen = new Pen(Color.FromArgb(45, 212, 191), 6f))
                    {
                        pen.StartCap = LineCap.Round;
                        pen.EndCap = LineCap.Round;
                        var arcRect = new Rectangle(12, 12, 40, 40);
                        g.DrawArc(pen, arcRect, 135, 270);
                    }

                    using (var needlePen = new Pen(Color.FromArgb(45, 212, 191), 3f))
                    {
                        needlePen.StartCap = LineCap.Round;
                        needlePen.EndCap = LineCap.Round;
                        g.DrawLine(needlePen, 32, 32, 46, 18);
                    }

                    using (var dotBrush = new SolidBrush(Color.FromArgb(45, 212, 191)))
                    {
                        g.FillEllipse(dotBrush, 29, 29, 6, 6);
                    }
                }

                IntPtr hIcon = bmp.GetHicon();
                try
                {
                    using (var tempIcon = Icon.FromHandle(hIcon))
                    {
                        cached = (Icon)tempIcon.Clone();
                    }
                }
                finally
                {
                    try { NativeMethods.DestroyIcon(hIcon); } catch { }
                }

                return cached;
            }
        }
        catch
        {
            try
            {
                return (Icon)SystemIcons.Application.Clone();
            }
            catch
            {
                return null;
            }
        }
    }

    private static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);
    }
}

    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(0x14, 0x15, 0x1C);
        public static readonly Color Card = Color.FromArgb(0x1F, 0x21, 0x2B);
        public static readonly Color CardBorder = Color.FromArgb(0x2C, 0x2F, 0x3D);
        public static readonly Color Accent = Color.FromArgb(0x2D, 0xD4, 0xBF);
        public static readonly Color Accent2 = Color.FromArgb(0xFB, 0xBF, 0x24);
        public static readonly Color TextMain = Color.FromArgb(0xF2, 0xF3, 0xF7);
        public static readonly Color TextSub = Color.FromArgb(0x9A, 0xA0, 0xB4);
        public static readonly Color Danger = Color.FromArgb(0xF8, 0x71, 0x71);
        public static readonly Color Success = Color.FromArgb(0x34, 0xD3, 0x99);

        public static Font F(float size, bool bold)
        {
            FontStyle style = bold ? FontStyle.Bold : FontStyle.Regular;
            return new Font("Microsoft JhengHei", size, style);
        }
    }

    public class CardPanel : Panel
    {
        public CardPanel()
        {
            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.UserPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();
            this.BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, this.Width - 1, this.Height - 1);
            int radius = 16;

            using (GraphicsPath path = GetRoundedRectanglePath(rect, radius))
            using (SolidBrush brush = new SolidBrush(Theme.Card))
            using (Pen pen = new Pen(Theme.CardBorder, 1f))
            {
                g.FillPath(brush, path);
                g.DrawPath(pen, path);
            }
        }

        private GraphicsPath GetRoundedRectanglePath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.StartFigure();
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    public class MiniBlockForm : Form
    {
        private Settings settings;
        private Action restoreAction;
        private Action openSettingsAction;
        private Action toggleBlackoutAction;
        private Action toggleFocusAction;
        private Action exitAppAction;

        private bool isDragging;
        private Point dragStartPoint;
        private bool hasMoved;

        private PictureBox pbIcon;
        private Label lblClock;
        private Label lblCpu;
        private Label lblRam;
        private Label lblFocus;
        private Label lblChime;

        public MiniBlockForm(Settings settings, Action restore, Action openSettings, Action toggleBlackout, Action toggleFocus, Action exitApp)
        {
            this.settings = settings;
            this.restoreAction = restore;
            this.openSettingsAction = openSettings;
            this.toggleBlackoutAction = toggleBlackout;
            this.toggleFocusAction = toggleFocus;
            this.exitAppAction = exitApp;

            this.Width = 300;
            this.Height = 118;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = false;
            this.StartPosition = FormStartPosition.Manual;
            this.BackColor = Theme.Bg;

            try
            {
                this.Opacity = settings.Opacity;
            }
            catch
            {
                this.Opacity = 1.0;
            }

            this.SetStyle(ControlStyles.AllPaintingInWmPaint |
                          ControlStyles.UserPaint |
                          ControlStyles.OptimizedDoubleBuffer |
                          ControlStyles.ResizeRedraw, true);
            this.UpdateStyles();

            InitializeCustomComponents();
            SetupContextMenu();
            SetupDragEvents(this);

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            if (settings.MiniX >= 0 && settings.MiniY >= 0)
            {
                int x = Math.Max(wa.Left, Math.Min(settings.MiniX, wa.Right - this.Width));
                int y = Math.Max(wa.Top, Math.Min(settings.MiniY, wa.Bottom - this.Height));
                this.Location = new Point(x, y);
            }
            else
            {
                this.Location = new Point(wa.Right - this.Width - 16, wa.Bottom - this.Height - 16);
            }
        }

        private void InitializeCustomComponents()
        {
            Panel cardPanel = new CardPanel();
            cardPanel.Dock = DockStyle.Fill;
            SetupDragEvents(cardPanel);

            Panel accentBar = new Panel();
            accentBar.Width = 4;
            accentBar.Height = this.Height - 20;
            accentBar.Location = new Point(8, 10);
            accentBar.BackColor = Theme.Accent;
            SetupDragEvents(accentBar);
            cardPanel.Controls.Add(accentBar);

            pbIcon = new PictureBox();
            pbIcon.Size = new Size(32, 32);
            pbIcon.Location = new Point(20, 16);
            pbIcon.SizeMode = PictureBoxSizeMode.Zoom;
            try
            {
                Icon appIcon = AppIcon.Get();
                if (appIcon != null)
                {
                    pbIcon.Image = appIcon.ToBitmap();
                }
            }
            catch
            {
            }
            SetupDragEvents(pbIcon);
            cardPanel.Controls.Add(pbIcon);

            lblClock = new Label();
            lblClock.Font = Theme.F(14f, true);
            lblClock.ForeColor = Theme.TextMain;
            lblClock.Location = new Point(62, 12);
            lblClock.Size = new Size(120, 26);
            lblClock.Text = "00:00:00";
            lblClock.BackColor = Theme.Card;
            SetupDragEvents(lblClock);
            cardPanel.Controls.Add(lblClock);

            lblCpu = new Label();
            lblCpu.Font = Theme.F(9f, false);
            lblCpu.ForeColor = Theme.TextSub;
            lblCpu.Location = new Point(190, 14);
            lblCpu.Size = new Size(95, 20);
            lblCpu.Text = "CPU: 0%";
            lblCpu.TextAlign = ContentAlignment.TopRight;
            lblCpu.BackColor = Theme.Card;
            SetupDragEvents(lblCpu);
            cardPanel.Controls.Add(lblCpu);

            lblRam = new Label();
            lblRam.Font = Theme.F(9f, false);
            lblRam.ForeColor = Theme.TextSub;
            lblRam.Location = new Point(190, 36);
            lblRam.Size = new Size(95, 20);
            lblRam.Text = "RAM: 0%";
            lblRam.TextAlign = ContentAlignment.TopRight;
            lblRam.BackColor = Theme.Card;
            SetupDragEvents(lblRam);
            cardPanel.Controls.Add(lblRam);

            lblFocus = new Label();
            lblFocus.Font = Theme.F(9f, false);
            lblFocus.ForeColor = Theme.TextMain;
            lblFocus.Location = new Point(62, 58);
            lblFocus.Size = new Size(225, 20);
            lblFocus.Text = "專注模式: 關閉";
            lblFocus.BackColor = Theme.Card;
            SetupDragEvents(lblFocus);
            cardPanel.Controls.Add(lblFocus);

            lblChime = new Label();
            lblChime.Font = Theme.F(8.5f, false);
            lblChime.ForeColor = Theme.TextSub;
            lblChime.Location = new Point(62, 80);
            lblChime.Size = new Size(225, 20);
            lblChime.Text = "下次整點報時: --:--";
            lblChime.BackColor = Theme.Card;
            SetupDragEvents(lblChime);
            cardPanel.Controls.Add(lblChime);

            this.Controls.Add(cardPanel);
        }

        private void SetupContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("還原主控台", null, (s, e) => { if (restoreAction != null) restoreAction(); });
            menu.Items.Add("設定", null, (s, e) => { if (openSettingsAction != null) openSettingsAction(); });
            menu.Items.Add("黑屏切換", null, (s, e) => { if (toggleBlackoutAction != null) toggleBlackoutAction(); });
            menu.Items.Add("專注模式開關", null, (s, e) => { if (toggleFocusAction != null) toggleFocusAction(); });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("結束", null, (s, e) => { if (exitAppAction != null) exitAppAction(); });

            this.ContextMenuStrip = menu;
        }

        private void SetupDragEvents(Control c)
        {
            c.MouseDown += OnControlMouseDown;
            c.MouseMove += OnControlMouseMove;
            c.MouseUp += OnControlMouseUp;
            c.DoubleClick += OnControlDoubleClick;
        }

        private void OnControlMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                isDragging = true;
                hasMoved = false;
                dragStartPoint = e.Location;
            }
        }

        private void OnControlMouseMove(object sender, MouseEventArgs e)
        {
            if (isDragging)
            {
                Control c = sender as Control;
                Point clientPoint = e.Location;
                Point screenPoint = c != null ? c.PointToScreen(clientPoint) : this.PointToScreen(clientPoint);

                int deltaX = screenPoint.X - (this.Location.X + dragStartPoint.X);
                int deltaY = screenPoint.Y - (this.Location.Y + dragStartPoint.Y);

                if (Math.Abs(deltaX) > 2 || Math.Abs(deltaY) > 2)
                {
                    hasMoved = true;
                }

                this.Location = new Point(screenPoint.X - dragStartPoint.X, screenPoint.Y - dragStartPoint.Y);
            }
        }

        private void OnControlMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && isDragging)
            {
                isDragging = false;
                if (hasMoved)
                {
                    settings.MiniX = this.Location.X;
                    settings.MiniY = this.Location.Y;
                    try
                    {
                        settings.Save();
                    }
                    catch
                    {
                    }
                }
            }
        }

        private void OnControlDoubleClick(object sender, EventArgs e)
        {
            if (restoreAction != null)
            {
                restoreAction();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath path = GetRoundedRectanglePath(new Rectangle(0, 0, this.Width, this.Height), 16))
            {
                this.Region = new Region(path);
            }
        }

        private GraphicsPath GetRoundedRectanglePath(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            path.StartFigure();
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            try
            {
                NativeMethods.SendToBottom(this);
            }
            catch
            {
            }
        }

        public void UpdateInfo(string clock, double cpu, double ram, string focusText, string chimeText)
        {
            if (lblClock != null) lblClock.Text = clock;

            if (lblCpu != null)
            {
                lblCpu.Text = "CPU: " + cpu.ToString("0.0") + "%";
                if (cpu > 80.0)
                {
                    lblCpu.ForeColor = Theme.Danger;
                    lblCpu.Font = Theme.F(9f, true);
                }
                else
                {
                    lblCpu.ForeColor = Theme.TextSub;
                    lblCpu.Font = Theme.F(9f, false);
                }
            }

            if (lblRam != null)
            {
                lblRam.Text = "RAM: " + ram.ToString("0.0") + "%";
                if (ram > 80.0)
                {
                    lblRam.ForeColor = Theme.Danger;
                    lblRam.Font = Theme.F(9f, true);
                }
                else
                {
                    lblRam.ForeColor = Theme.TextSub;
                    lblRam.Font = Theme.F(9f, false);
                }
            }

            if (lblFocus != null) lblFocus.Text = focusText;
            if (lblChime != null) lblChime.Text = chimeText;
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

    private Panel pageHome;
    private Panel pageAudio;
    private Panel pageFocus;
    private Panel pageSettings;
    private Button[] tabButtons;
    private Label lblDate;
    private Label lblCpuBig;
    private Label lblRamBig;
    private Label lblFocusBig;
    private Label lblFocusDetail;
    private Panel barCpuBg;
    private Panel barCpuFill;
    private Panel barRamBg;
    private Panel barRamFill;
    private int currentPage;
    private Button btnFocusPage;

    private bool suppressBottomOnce = false;
    private MiniBlockForm miniBlock;
    private bool exiting = false;
    private double lastCpu = 0;
    private double lastRam = 0;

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
        try { settings.Load(); ErrorLog.Stage("設定載入完成"); }
        catch (Exception ex) { ErrorLog.Write("設定載入失敗，使用預設值", ex); settings = new Settings(); }

        try { chimeEngine = new ChimeEngine(settings); }
        catch (Exception ex) { ErrorLog.Write("報時引擎初始化失敗", ex); try { chimeEngine = new ChimeEngine(new Settings()); } catch { } }

        try { dockForm = new DockForm(settings); ErrorLog.Stage("Dock 建立完成"); }
        catch (Exception ex) { ErrorLog.Write("Dock 建立失敗", ex); }

        InitializeComponentLayout();
        ErrorLog.Stage("主視窗版面建立完成");

        try { ApplySettingsToUI(); } catch (Exception ex) { ErrorLog.Write("套用設定到介面失敗", ex); }

        try { RegisterHotkeys(); ErrorLog.Stage("快捷鍵註冊完成"); }
        catch (Exception ex) { ErrorLog.Write("快捷鍵註冊失敗", ex); }

        timer = new Timer();
        timer.Interval = 1000;
        timer.Tick += new EventHandler(OnTimerTick);
        timer.Start();

        if (settings.DockVisible && dockForm != null)
        {
            try { dockForm.Show(); } catch (Exception ex) { ErrorLog.Write("Dock 顯示失敗", ex); }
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
        this.SuspendLayout();
        this.ClientSize = new System.Drawing.Size(440, 740);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.MinimizeBox = true;
        this.Text = "DeskConsole 主控台 v" + AppInfo.Version;
        try { Icon ic = AppIcon.Get(); if (ic != null) this.Icon = ic; } catch { }
        this.BackColor = Theme.Bg;
        this.Font = Theme.F(10, false);

        lblClock = new Label();
        lblSysInfo = new Label();
        lblCpu = new Label();
        lblRam = new Label();
        lblFocusStatus = new Label();
        lblChimeStatus = new Label();
        lblHint = new Label();
        btnBlackout = new Button();
        btnDock = new Button();
        btnFocus = new Button();
        btnSettings = new Button();
        btnRefreshAudio = new Button();
        audioPanel = new AudioMixerPanel();

        Label lblAppTitle = new Label();
        lblAppTitle.Text = "DeskConsole v" + AppInfo.Version;
        lblAppTitle.Font = Theme.F(11, true);
        lblAppTitle.ForeColor = Theme.Accent;
        lblAppTitle.Location = new System.Drawing.Point(16, 12);
        lblAppTitle.Size = new System.Drawing.Size(160, 24);
        lblAppTitle.BackColor = Theme.Bg;
        lblAppTitle.AutoSize = false;
        this.Controls.Add(lblAppTitle);

        lblClock.Font = Theme.F(22, true);
        lblClock.BackColor = Theme.Bg;
        lblClock.ForeColor = Theme.TextMain;
        lblClock.Location = new System.Drawing.Point(16, 32);
        lblClock.Size = new System.Drawing.Size(300, 44);
        lblClock.Text = "--:--:--";
        lblClock.AutoSize = false;
        this.Controls.Add(lblClock);

        lblDate = new Label();
        lblDate.Font = Theme.F(9, false);
        lblDate.BackColor = Theme.Bg;
        lblDate.ForeColor = Theme.TextSub;
        lblDate.Location = new System.Drawing.Point(18, 76);
        lblDate.Size = new System.Drawing.Size(250, 20);
        lblDate.AutoSize = false;
        this.Controls.Add(lblDate);

        btnSettings.Text = "⚙ 設定";
        btnSettings.Font = Theme.F(9, true);
        btnSettings.BackColor = Theme.Card;
        btnSettings.ForeColor = Theme.TextMain;
        btnSettings.FlatStyle = FlatStyle.Flat;
        btnSettings.FlatAppearance.BorderColor = Theme.CardBorder;
        btnSettings.Location = new System.Drawing.Point(344, 24);
        btnSettings.Size = new System.Drawing.Size(80, 32);
        btnSettings.Click += OnBtnSettings;
        this.Controls.Add(btnSettings);

        Panel pnlTab = new Panel();
        pnlTab.Location = new System.Drawing.Point(0, 676);
        pnlTab.Size = new System.Drawing.Size(440, 64);
        pnlTab.BackColor = Theme.Card;
        this.Controls.Add(pnlTab);

        tabButtons = new Button[4];
        string[] tabNames = new string[] { "主控台", "音控台", "專注", "設定" };
        int tabW = 440 / 4;
        for (int i = 0; i < 4; i++)
        {
            Button b = new Button();
            b.Text = tabNames[i];
            b.Font = Theme.F(12, true);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.Location = new System.Drawing.Point(i * tabW, 0);
            b.Size = new System.Drawing.Size(tabW, 64);
            int idx = i;
            b.Click += (s, e) => ShowPage(idx);
            pnlTab.Controls.Add(b);
            tabButtons[i] = b;
        }

        pageHome = CreatePagePanel();
        pageAudio = CreatePagePanel();
        pageFocus = CreatePagePanel();
        pageSettings = CreatePagePanel();

        BuildHomePage();
        BuildAudioPage();
        BuildFocusPage();
        BuildSettingsPage();

        try { SetupTray(); ErrorLog.Stage("系統匣建立完成"); } catch (Exception ex) { ErrorLog.Write("系統匣建立失敗", ex); }
        ShowPage(0);
        this.ResumeLayout(true);
        lblAppTitle.BringToFront();
        lblClock.BringToFront();
        lblDate.BringToFront();
        btnSettings.BringToFront();
    }

    private Panel CreatePagePanel()
    {
        Panel p = new Panel();
        p.Location = new System.Drawing.Point(16, 106);
        p.Size = new System.Drawing.Size(408, 560);
        p.BackColor = Color.Transparent;
        p.Visible = false;
        this.Controls.Add(p);
        return p;
    }

    private void BuildHomePage()
    {
        CardPanel cardCpu = new CardPanel();
        cardCpu.Location = new System.Drawing.Point(0, 0);
        cardCpu.Size = new System.Drawing.Size(198, 100);
        pageHome.Controls.Add(cardCpu);

        Label lblCpuTitle = new Label();
        lblCpuTitle.Text = "CPU 使用率";
        lblCpuTitle.Font = Theme.F(9, false);
        lblCpuTitle.ForeColor = Theme.TextSub;
        lblCpuTitle.Location = new System.Drawing.Point(12, 10);
        lblCpuTitle.Size = new System.Drawing.Size(170, 18);
        lblCpuTitle.AutoSize = false;
        cardCpu.Controls.Add(lblCpuTitle);

        lblCpu.Location = new System.Drawing.Point(12, 30);
        lblCpu.Size = new System.Drawing.Size(174, 38);
        lblCpu.Font = Theme.F(18, true);
        lblCpu.ForeColor = Theme.TextMain;
        lblCpu.Text = "CPU: 0%";
        lblCpu.AutoSize = false;
        cardCpu.Controls.Add(lblCpu);

        barCpuBg = new Panel();
        barCpuBg.Location = new System.Drawing.Point(14, 74);
        barCpuBg.Size = new System.Drawing.Size(170, 8);
        barCpuBg.BackColor = Theme.CardBorder;
        barCpuBg.Controls.Add(barCpuFill = new Panel { Location = Point.Empty, Size = new Size(0, 8), BackColor = Theme.Accent });
        cardCpu.Controls.Add(barCpuBg);

        CardPanel cardRam = new CardPanel();
        cardRam.Location = new System.Drawing.Point(210, 0);
        cardRam.Size = new System.Drawing.Size(198, 100);
        pageHome.Controls.Add(cardRam);

        Label lblRamTitle = new Label();
        lblRamTitle.Text = "RAM 記憶體";
        lblRamTitle.Font = Theme.F(9, false);
        lblRamTitle.ForeColor = Theme.TextSub;
        lblRamTitle.Location = new System.Drawing.Point(12, 10);
        lblRamTitle.Size = new System.Drawing.Size(170, 18);
        lblRamTitle.AutoSize = false;
        cardRam.Controls.Add(lblRamTitle);

        lblRam.Location = new System.Drawing.Point(12, 30);
        lblRam.Size = new System.Drawing.Size(174, 38);
        lblRam.Font = Theme.F(15, true);
        lblRam.ForeColor = Theme.TextMain;
        lblRam.Text = "RAM: 0% (0/0 GB)";
        lblRam.AutoSize = false;
        cardRam.Controls.Add(lblRam);

        barRamBg = new Panel();
        barRamBg.Location = new System.Drawing.Point(14, 74);
        barRamBg.Size = new System.Drawing.Size(170, 8);
        barRamBg.BackColor = Theme.CardBorder;
        barRamBg.Controls.Add(barRamFill = new Panel { Location = Point.Empty, Size = new Size(0, 8), BackColor = Theme.Accent2 });
        cardRam.Controls.Add(barRamBg);

        CardPanel cardSys = new CardPanel();
        cardSys.Location = new System.Drawing.Point(0, 112);
        cardSys.Size = new System.Drawing.Size(408, 64);
        pageHome.Controls.Add(cardSys);

        lblSysInfo.Location = new System.Drawing.Point(12, 12);
        lblSysInfo.Size = new System.Drawing.Size(384, 40);
        lblSysInfo.Font = Theme.F(9, false);
        lblSysInfo.ForeColor = Theme.TextSub;
        lblSysInfo.Text = "系統資訊載入中...\n...";
        lblSysInfo.AutoSize = false;
        cardSys.Controls.Add(lblSysInfo);

        CardPanel cardStatus = new CardPanel();
        cardStatus.Location = new System.Drawing.Point(0, 188);
        cardStatus.Size = new System.Drawing.Size(408, 80);
        pageHome.Controls.Add(cardStatus);

        lblFocusStatus.Location = new System.Drawing.Point(12, 12);
        lblFocusStatus.Size = new System.Drawing.Size(384, 24);
        lblFocusStatus.Font = Theme.F(10, true);
        lblFocusStatus.ForeColor = Theme.TextMain;
        lblFocusStatus.Text = "專注狀態：正常";
        lblFocusStatus.AutoSize = false;
        cardStatus.Controls.Add(lblFocusStatus);

        lblChimeStatus.Location = new System.Drawing.Point(12, 44);
        lblChimeStatus.Size = new System.Drawing.Size(384, 24);
        lblChimeStatus.Font = Theme.F(10, false);
        lblChimeStatus.ForeColor = Theme.TextSub;
        lblChimeStatus.Text = "報時狀態：啟用";
        lblChimeStatus.AutoSize = false;
        cardStatus.Controls.Add(lblChimeStatus);

        int btnY = 280;
        int btnW = 196;
        int btnH = 52;

        StyleQuickButton(btnBlackout, "黑屏切換", 0, btnY, btnW, btnH, OnBtnBlackout);
        StyleQuickButton(btnDock, "Dock 開關", 212, btnY, btnW, btnH, OnBtnDock);
        StyleQuickButton(btnFocus, "開始專注", 0, btnY + 60, btnW, btnH, OnBtnFocus);
        
        Button btnSetQuick = new Button();
        StyleQuickButton(btnSetQuick, "開啟設定", 212, btnY + 60, btnW, btnH, OnBtnSettings);
    }

    private void StyleQuickButton(Button btn, string text, int x, int y, int w, int h, EventHandler handler)
    {
        btn.Text = text;
        btn.Font = Theme.F(11, true);
        btn.BackColor = Theme.Card;
        btn.ForeColor = Theme.TextMain;
        btn.FlatStyle = FlatStyle.Flat;
        btn.FlatAppearance.BorderColor = Theme.CardBorder;
        btn.Location = new System.Drawing.Point(x, y);
        btn.Size = new System.Drawing.Size(w, h);
        if (handler != null) btn.Click += handler;
        pageHome.Controls.Add(btn);
    }

    private void BuildAudioPage()
    {
        Label lblAudioTitle = new Label();
        lblAudioTitle.Text = "音控台";
        lblAudioTitle.Font = Theme.F(14, true);
        lblAudioTitle.ForeColor = Theme.TextMain;
        lblAudioTitle.Location = new System.Drawing.Point(0, 0);
        lblAudioTitle.Size = new System.Drawing.Size(200, 30);
        lblAudioTitle.AutoSize = false;
        pageAudio.Controls.Add(lblAudioTitle);

        btnRefreshAudio.Text = "重新整理";
        btnRefreshAudio.Font = Theme.F(9, false);
        btnRefreshAudio.BackColor = Theme.Card;
        btnRefreshAudio.ForeColor = Theme.TextMain;
        btnRefreshAudio.FlatStyle = FlatStyle.Flat;
        btnRefreshAudio.FlatAppearance.BorderColor = Theme.CardBorder;
        btnRefreshAudio.Location = new System.Drawing.Point(308, 0);
        btnRefreshAudio.Size = new System.Drawing.Size(100, 30);
        btnRefreshAudio.Click += OnBtnRefreshAudio;
        pageAudio.Controls.Add(btnRefreshAudio);

        audioPanel.Location = new System.Drawing.Point(0, 40);
        audioPanel.Size = new System.Drawing.Size(408, 520);
        pageAudio.Controls.Add(audioPanel);
    }

    private void BuildFocusPage()
    {
        CardPanel cardFocusMain = new CardPanel();
        cardFocusMain.Location = new System.Drawing.Point(0, 0);
        cardFocusMain.Size = new System.Drawing.Size(408, 260);
        pageFocus.Controls.Add(cardFocusMain);

        lblFocusBig = new Label();
        lblFocusBig.Text = "專注模式";
        lblFocusBig.Font = Theme.F(20, true);
        lblFocusBig.ForeColor = Theme.TextMain;
        lblFocusBig.Location = new System.Drawing.Point(16, 16);
        lblFocusBig.Size = new System.Drawing.Size(376, 36);
        lblFocusBig.AutoSize = false;
        cardFocusMain.Controls.Add(lblFocusBig);

        lblFocusDetail = new Label();
        lblFocusDetail.Text = "目前狀態：未開始專注\n點擊下方按鈕開始專注計時";
        lblFocusDetail.Font = Theme.F(11, false);
        lblFocusDetail.ForeColor = Theme.TextSub;
        lblFocusDetail.Location = new System.Drawing.Point(16, 60);
        lblFocusDetail.Size = new System.Drawing.Size(376, 60);
        lblFocusDetail.AutoSize = false;
        cardFocusMain.Controls.Add(lblFocusDetail);

        btnFocusPage = new Button();
        btnFocusPage.Text = "開始專注";
        btnFocusPage.Font = Theme.F(12, true);
        btnFocusPage.BackColor = Theme.Accent;
        btnFocusPage.ForeColor = Color.White;
        btnFocusPage.FlatStyle = FlatStyle.Flat;
        btnFocusPage.FlatAppearance.BorderSize = 0;
        btnFocusPage.Location = new System.Drawing.Point(16, 130);
        btnFocusPage.Size = new System.Drawing.Size(376, 48);
        btnFocusPage.Click += OnBtnFocus;
        cardFocusMain.Controls.Add(btnFocusPage);

        Button btnFocusSet = new Button();
        btnFocusSet.Text = "開啟專注設定";
        btnFocusSet.Font = Theme.F(10, false);
        btnFocusSet.BackColor = Theme.Card;
        btnFocusSet.ForeColor = Theme.TextMain;
        btnFocusSet.FlatStyle = FlatStyle.Flat;
        btnFocusSet.FlatAppearance.BorderColor = Theme.CardBorder;
        btnFocusSet.Location = new System.Drawing.Point(16, 190);
        btnFocusSet.Size = new System.Drawing.Size(376, 44);
        btnFocusSet.Click += OnBtnSettings;
        cardFocusMain.Controls.Add(btnFocusSet);

        CardPanel cardInfo = new CardPanel();
        cardInfo.Location = new System.Drawing.Point(0, 272);
        cardInfo.Size = new System.Drawing.Size(408, 160);
        pageFocus.Controls.Add(cardInfo);

        Label lblInfoTitle = new Label();
        lblInfoTitle.Text = "專注模式說明";
        lblInfoTitle.Font = Theme.F(11, true);
        lblInfoTitle.ForeColor = Theme.TextMain;
        lblInfoTitle.Location = new System.Drawing.Point(16, 16);
        lblInfoTitle.Size = new System.Drawing.Size(376, 24);
        lblInfoTitle.AutoSize = false;
        cardInfo.Controls.Add(lblInfoTitle);

        Label lblInfoDesc = new Label();
        lblInfoDesc.Text = "• 黑屏其他螢幕、靜音白名單以外程式\n• 暫停報時、隱藏 Dock、自動啟動程式\n• 可設定計時，時間到提醒並自動結束\n細項在設定視窗的專注分頁逐項開關";
        lblInfoDesc.Font = Theme.F(10, false);
        lblInfoDesc.ForeColor = Theme.TextSub;
        lblInfoDesc.Location = new System.Drawing.Point(16, 48);
        lblInfoDesc.Size = new System.Drawing.Size(376, 90);
        lblInfoDesc.AutoSize = false;
        cardInfo.Controls.Add(lblInfoDesc);
    }

    private void BuildSettingsPage()
    {
        CardPanel cardSetMain = new CardPanel();
        cardSetMain.Location = new System.Drawing.Point(0, 0);
        cardSetMain.Size = new System.Drawing.Size(408, 300);
        pageSettings.Controls.Add(cardSetMain);

        Label lblSetTitle = new Label();
        lblSetTitle.Text = "系統與功能設定";
        lblSetTitle.Font = Theme.F(16, true);
        lblSetTitle.ForeColor = Theme.TextMain;
        lblSetTitle.Location = new System.Drawing.Point(16, 16);
        lblSetTitle.Size = new System.Drawing.Size(376, 30);
        lblSetTitle.AutoSize = false;
        cardSetMain.Controls.Add(lblSetTitle);

        Label lblSetDesc = new Label();
        lblSetDesc.Text = "Dock 靠邊懸浮、整點報時、全域快捷鍵與各項進階功能均可在完整設定視窗中進行調整。";
        lblSetDesc.Font = Theme.F(10, false);
        lblSetDesc.ForeColor = Theme.TextSub;
        lblSetDesc.Location = new System.Drawing.Point(16, 56);
        lblSetDesc.Size = new System.Drawing.Size(376, 50);
        lblSetDesc.AutoSize = false;
        cardSetMain.Controls.Add(lblSetDesc);

        Button btnFullSet = new Button();
        btnFullSet.Text = "開啟完整設定視窗";
        btnFullSet.Font = Theme.F(12, true);
        btnFullSet.BackColor = Theme.Accent;
        btnFullSet.ForeColor = Color.White;
        btnFullSet.FlatStyle = FlatStyle.Flat;
        btnFullSet.FlatAppearance.BorderSize = 0;
        btnFullSet.Location = new System.Drawing.Point(16, 120);
        btnFullSet.Size = new System.Drawing.Size(376, 48);
        btnFullSet.Click += OnBtnSettings;
        cardSetMain.Controls.Add(btnFullSet);

        CardPanel cardHotkey = new CardPanel();
        cardHotkey.Location = new System.Drawing.Point(0, 312);
        cardHotkey.Size = new System.Drawing.Size(408, 180);
        pageSettings.Controls.Add(cardHotkey);

        Label lblHkTitle = new Label();
        lblHkTitle.Text = "快捷鍵提示";
        lblHkTitle.Font = Theme.F(11, true);
        lblHkTitle.ForeColor = Theme.TextMain;
        lblHkTitle.Location = new System.Drawing.Point(16, 16);
        lblHkTitle.Size = new System.Drawing.Size(376, 24);
        lblHkTitle.AutoSize = false;
        cardHotkey.Controls.Add(lblHkTitle);

        lblHint.Location = new System.Drawing.Point(16, 48);
        lblHint.Size = new System.Drawing.Size(376, 110);
        lblHint.Font = Theme.F(9, false);
        lblHint.ForeColor = Theme.TextSub;
        lblHint.Text = "快捷鍵清單載入中...";
        lblHint.AutoSize = false;
        cardHotkey.Controls.Add(lblHint);
    }

    private void ShowPage(int index)
    {
        currentPage = index;
        pageHome.Visible = (index == 0);
        pageAudio.Visible = (index == 1);
        pageFocus.Visible = (index == 2);
        pageSettings.Visible = (index == 3);

        for (int i = 0; i < tabButtons.Length; i++)
        {
            if (i == index)
            {
                tabButtons[i].ForeColor = Theme.Accent;
                tabButtons[i].BackColor = Theme.Bg;
            }
            else
            {
                tabButtons[i].ForeColor = Theme.TextSub;
                tabButtons[i].BackColor = Theme.Card;
            }
        }

        if (index == 1 && audioPanel != null)
        {
            try { audioPanel.EnsureStarted(); } catch { }
            try { audioPanel.RefreshMixer(); } catch { }
        }
    }

    public void SyncFocusPage()
    {
        if (lblFocusDetail != null)
        {
            lblFocusDetail.Text = lblFocusStatus.Text;
            lblFocusDetail.ForeColor = lblFocusStatus.ForeColor;
        }
        if (btnFocusPage != null && btnFocus != null)
        {
            btnFocusPage.Text = btnFocus.Text;
        }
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
            trayIcon.Icon = AppIcon.Get();
        }
        catch
        {
        }
        trayIcon.Text = "DeskConsole v" + AppInfo.Version;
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

    public void DebugNavigate(string arg)
    {
        try
        {
            if (arg.StartsWith("--page="))
            {
                int n = 0;
                int.TryParse(arg.Substring(7), out n);
                ShowPage(n);
            }
            else if (arg == "--mini")
            {
                Timer t = new Timer();
                t.Interval = 600;
                t.Tick += delegate { t.Stop(); CollapseToMini(); };
                t.Start();
            }
            else if (arg == "--settings") OpenSettings();
        }
        catch { }
    }

    private void ToggleConsole()
    {
        if (this.Visible && this.WindowState != FormWindowState.Minimized)
        {
            CollapseToMini();
        }
        else
        {
            RestoreConsole();
        }
    }

    private void CollapseToMini()
    {
        try
        {
            if (miniBlock == null || miniBlock.IsDisposed)
            {
                miniBlock = new MiniBlockForm(settings,
                    delegate { RestoreConsole(); },
                    delegate { OpenSettings(); },
                    delegate { Blackout.Toggle(settings); },
                    delegate { ToggleFocus(); },
                    delegate { ExitApp(); });
            }
            miniBlock.Opacity = settings.Opacity;
            miniBlock.Show();
            UpdateMiniBlock();
        }
        catch { }
        this.ShowInTaskbar = false;
        this.Hide();
    }

    private void RestoreConsole()
    {
        try { if (miniBlock != null && !miniBlock.IsDisposed) miniBlock.Hide(); } catch { }
        suppressBottomOnce = true;
        this.Show();
        this.ShowInTaskbar = true;
        this.WindowState = FormWindowState.Normal;
        this.Activate();
    }

    public void ActivateFromSecondInstance()
    {
        try
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new MethodInvoker(ActivateFromSecondInstance));
                return;
            }
            RestoreConsole();
            this.BringToFront();
            this.Activate();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("第二實例喚醒主控台失敗", ex);
        }
    }

    private void ExitApp()
    {
        exiting = true;
        try { trayIcon.Visible = false; } catch { }
        try { if (miniBlock != null) miniBlock.Close(); } catch { }
        try { if (dockForm != null) dockForm.Close(); } catch { }
        Application.Exit();
    }

    private void UpdateMiniBlock()
    {
        try
        {
            if (miniBlock == null || miniBlock.IsDisposed || !miniBlock.Visible) return;
            miniBlock.UpdateInfo(DateTime.Now.ToString("HH:mm"),
                lastCpu, lastRam,
                lblFocusStatus != null ? lblFocusStatus.Text : "",
                lblChimeStatus != null ? lblChimeStatus.Text : "");
        }
        catch { }
    }

    private void ToggleDock()
    {
        settings.DockVisible = !settings.DockVisible;
        if (dockForm == null) return;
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
        lblClock.Text = now.ToString("HH:mm:ss");
        if (lblDate != null) lblDate.Text = now.ToString("yyyy/MM/dd dddd");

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
        string ramText = string.Format("RAM: {0:F1}% ({1:F1}/{2:F1}G)", ramPct, ramUsed, ramTotal);

        lastCpu = cpu; lastRam = ramPct;
        lblCpu.Text = cpuText;
        lblRam.Text = ramText;
        if (cpu > 80.0)
        {
            lblCpu.ForeColor = Theme.Danger;
            lblCpu.Font = new Font("Microsoft JhengHei", 16F, FontStyle.Bold, GraphicsUnit.Point, 136);
        }
        else
        {
            lblCpu.ForeColor = Color.FromArgb(200, 200, 200);
            lblCpu.Font = new Font("Microsoft JhengHei", 16F, FontStyle.Regular, GraphicsUnit.Point, 136);
        }
        if (ramPct > 80.0)
        {
            lblRam.ForeColor = Theme.Danger;
            lblRam.Font = new Font("Microsoft JhengHei", 13F, FontStyle.Bold, GraphicsUnit.Point, 136);
        }
        else
        {
            lblRam.ForeColor = Color.FromArgb(200, 200, 200);
            lblRam.Font = new Font("Microsoft JhengHei", 13F, FontStyle.Regular, GraphicsUnit.Point, 136);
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
            if (barCpuFill != null && barCpuBg != null)
            {
                int w = (int)(barCpuBg.Width * Math.Min(100.0, Math.Max(0.0, cpu)) / 100.0);
                barCpuFill.Width = w;
                barCpuFill.BackColor = cpu > 80.0 ? Theme.Danger : Theme.Accent;
            }
            if (barRamFill != null && barRamBg != null)
            {
                int w2 = (int)(barRamBg.Width * Math.Min(100.0, Math.Max(0.0, ramPct)) / 100.0);
                barRamFill.Width = w2;
                barRamFill.BackColor = ramPct > 80.0 ? Theme.Danger : Theme.Accent;
            }
        }
        catch { }
        try { SyncFocusPage(); } catch { }
        UpdateMiniBlock();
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
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            CollapseToMini();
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
        ExitApp();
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
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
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
        int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string pRetVal);

        [PreserveSig]
        int GetProcessId(out uint pRetVal);

        [PreserveSig]
        int IsSystemSoundsSession();

        [PreserveSig]
        int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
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

        public static string LastStatus = string.Empty;

        public static List<SessionInfo> GetSessions()
        {
            var resultList = new List<SessionInfo>();
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            IAudioSessionManager2 manager = null;
            IAudioSessionEnumerator sessionEnum = null;
            int hr = 0;

            try
            {
                var enumeratorObj = new MMDeviceEnumeratorComObject();
                enumerator = enumeratorObj as IMMDeviceEnumerator;
                if (enumerator == null)
                {
                    LastStatus = "失敗階段：建立 IMMDeviceEnumerator 失敗";
                    return resultList;
                }

                hr = enumerator.GetDefaultAudioEndpoint(0, 1, out device);
                if (hr != 0 || device == null)
                {
                    LastStatus = "失敗階段：GetDefaultAudioEndpoint hr=0x" + hr.ToString("X");
                    return resultList;
                }

                var iidManager = typeof(IAudioSessionManager2).GUID;
                object activateObj = null;
                hr = device.Activate(ref iidManager, 23, IntPtr.Zero, out activateObj);
                if (hr != 0 || activateObj == null)
                {
                    LastStatus = "失敗階段：Activate IAudioSessionManager2 hr=0x" + hr.ToString("X");
                    return resultList;
                }

                manager = activateObj as IAudioSessionManager2;
                if (manager == null)
                {
                    LastStatus = "失敗階段：轉型 IAudioSessionManager2 失敗";
                    return resultList;
                }

                hr = manager.GetSessionEnumerator(out sessionEnum);
                if (hr != 0 || sessionEnum == null)
                {
                    LastStatus = "失敗階段：GetSessionEnumerator hr=0x" + hr.ToString("X");
                    return resultList;
                }

                int count = 0;
                hr = sessionEnum.GetCount(out count);
                if (hr != 0)
                {
                    LastStatus = "失敗階段：GetCount hr=0x" + hr.ToString("X");
                    return resultList;
                }

                int errorCount = 0;
                for (int i = 0; i < count; i++)
                {
                    IAudioSessionControl ctrl = null;
                    IAudioSessionControl2 ctrl2 = null;
                    ISimpleAudioVolume simpleVol = null;
                    try
                    {
                        hr = sessionEnum.GetSession(i, out ctrl);
                        if (hr != 0 || ctrl == null)
                        {
                            errorCount++;
                            continue;
                        }

                        ctrl2 = ctrl as IAudioSessionControl2;
                        simpleVol = ctrl as ISimpleAudioVolume;
                        if (simpleVol == null)
                        {
                            Marshal.ReleaseComObject(ctrl);
                            errorCount++;
                            continue;
                        }

                        uint pid = 0;
                        if (ctrl2 != null)
                        {
                            ctrl2.GetProcessId(out pid);
                        }

                        bool isSysSounds = false;
                        if (ctrl2 != null)
                        {
                            if (ctrl2.IsSystemSoundsSession() == 0)
                            {
                                isSysSounds = true;
                            }
                        }

                        string sessionName = string.Empty;
                        string dispName = null;
                        if (ctrl.GetDisplayName(out dispName) == 0 && !string.IsNullOrEmpty(dispName))
                        {
                            sessionName = dispName;
                        }

                        if (string.IsNullOrEmpty(sessionName))
                        {
                            if (isSysSounds)
                            {
                                sessionName = "系統音效";
                            }
                            else if (pid != 0)
                            {
                                try
                                {
                                    var proc = Process.GetProcessById((int)pid);
                                    if (proc != null && !string.IsNullOrEmpty(proc.MainWindowTitle))
                                    {
                                        sessionName = proc.MainWindowTitle;
                                    }
                                    else if (proc != null && !string.IsNullOrEmpty(proc.ProcessName))
                                    {
                                        sessionName = proc.ProcessName;
                                    }
                                }
                                catch (Exception)
                                {
                                }

                                if (string.IsNullOrEmpty(sessionName))
                                {
                                    sessionName = "程序 PID " + pid;
                                }
                            }
                            else
                            {
                                sessionName = "未知音訊工作階段";
                            }
                        }

                        float level = 0f;
                        simpleVol.GetMasterVolume(out level);

                        bool muted = false;
                        simpleVol.GetMute(out muted);

                        var info = new SessionInfo();
                        info.Name = sessionName;
                        info.ProcessId = pid;
                        info.Volume = simpleVol;
                        info.Level = level;
                        info.Muted = muted;
                        info.IsSystemSounds = isSysSounds;

                        resultList.Add(info);
                    }
                    catch (Exception)
                    {
                        errorCount++;
                        if (simpleVol != null)
                        {
                            try { Marshal.ReleaseComObject(simpleVol); } catch (Exception) { }
                        }
                        if (ctrl != null)
                        {
                            try { Marshal.ReleaseComObject(ctrl); } catch (Exception) { }
                        }
                    }
                }

                LastStatus = "音訊工作階段：" + resultList.Count + " 個";
                if (errorCount > 0)
                {
                    LastStatus = LastStatus + " (略過錯誤：" + errorCount + ")";
                }
            }
            catch (Exception ex)
            {
                LastStatus = "失敗階段：例外狀況 " + ex.Message;
            }
            finally
            {
                if (sessionEnum != null) { try { Marshal.ReleaseComObject(sessionEnum); } catch (Exception) { } }
                if (manager != null) { try { Marshal.ReleaseComObject(manager); } catch (Exception) { } }
                if (device != null) { try { Marshal.ReleaseComObject(device); } catch (Exception) { } }
                if (enumerator != null) { try { Marshal.ReleaseComObject(enumerator); } catch (Exception) { } }
            }

            return resultList;
        }

        private static bool GetEndpointVolume(out IAudioEndpointVolume endpointVol)
        {
            endpointVol = null;
            IMMDeviceEnumerator enumerator = null;
            IMMDevice device = null;
            try
            {
                enumerator = new MMDeviceEnumeratorComObject() as IMMDeviceEnumerator;
                if (enumerator == null) return false;

                if (enumerator.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device == null) return false;

                var iid = typeof(IAudioEndpointVolume).GUID;
                object obj = null;
                if (device.Activate(ref iid, 23, IntPtr.Zero, out obj) != 0 || obj == null) return false;

                endpointVol = obj as IAudioEndpointVolume;
                return endpointVol != null;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (device != null) { try { Marshal.ReleaseComObject(device); } catch (Exception) { } }
                if (enumerator != null) { try { Marshal.ReleaseComObject(enumerator); } catch (Exception) { } }
            }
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
        private Label lblStatus;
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
            this.topPanel.BackColor = Theme.Card;

            this.lblMasterTitle = new Label();
            this.lblMasterTitle.Text = "主音量";
            this.lblMasterTitle.ForeColor = Color.FromArgb(220, 220, 225);
            this.lblMasterTitle.Location = new Point(10, 12);
            this.lblMasterTitle.Size = new Size(55, 20);

            this.tbMaster = new TrackBar();
            this.tbMaster.Location = new Point(70, 8);
            this.tbMaster.Size = new Size(165, 30);
            this.tbMaster.Minimum = 0;
            this.tbMaster.Maximum = 100;
            this.tbMaster.TickStyle = TickStyle.None;
            this.tbMaster.MouseDown += new MouseEventHandler(OnTrackBarMouseDown);
            this.tbMaster.MouseUp += new MouseEventHandler(OnTrackBarMouseUp);
            this.tbMaster.Scroll += new EventHandler(OnMasterScroll);

            this.lblMasterVal = new Label();
            this.lblMasterVal.Text = "0%";
            this.lblMasterVal.ForeColor = Color.FromArgb(220, 220, 225);
            this.lblMasterVal.Location = new Point(240, 12);
            this.lblMasterVal.Size = new Size(40, 20);

            this.chkMasterMute = new CheckBox();
            this.chkMasterMute.Text = "靜音";
            this.chkMasterMute.ForeColor = Color.FromArgb(220, 220, 225);
            this.chkMasterMute.Location = new Point(285, 11);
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
            // 重新整理按鈕在音控台頁面標題列

            this.scrollPanel = new Panel();
            this.scrollPanel.Dock = DockStyle.Fill;
            this.scrollPanel.AutoScroll = true;
            this.scrollPanel.BackColor = Theme.Bg;

            this.lblError = new Label();
            this.lblError.Text = "無法取得音訊裝置（此功能需在 Windows 上執行）";
            this.lblError.ForeColor = Color.FromArgb(200, 100, 100);
            this.lblError.Location = new Point(20, 20);
            this.lblError.Size = new Size(400, 30);
            this.lblError.Visible = false;

            this.scrollPanel.Controls.Add(this.lblError);

            this.lblStatus = new Label();
            this.lblStatus.Text = "";
            this.lblStatus.ForeColor = Theme.TextSub;
            this.lblStatus.Font = Theme.F(8.5f, false);
            this.lblStatus.Dock = DockStyle.Bottom;
            this.lblStatus.Height = 20;
            this.Controls.Add(this.lblStatus);

            this.Controls.Add(this.scrollPanel);
            this.Controls.Add(this.topPanel);

            this.timerRefresh = new System.Windows.Forms.Timer();
            this.timerRefresh.Interval = 4000;
            this.timerRefresh.Tick += new EventHandler(OnTimerTick);
            // 音訊 COM 延遲到音控台頁面首次開啟才初始化，避免啟動時原生層崩潰拖垮整個程式
        }

        private bool audioStarted = false;

        public void EnsureStarted()
        {
            if (audioStarted) return;
            audioStarted = true;
            try { this.timerRefresh.Start(); } catch { }
            try { RefreshMixer(); }
            catch (Exception ex) { ErrorLog.Write("音控台首次初始化失敗", ex); }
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
                    try { AudioApi.GetSessions(); } catch { }
                    if (this.lblStatus != null) this.lblStatus.Text = "主音量取得失敗；" + AudioApi.LastStatus;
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
                if (this.lblStatus != null) this.lblStatus.Text = AudioApi.LastStatus;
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
                lblName.Size = new Size(105, 20);
                lblName.AutoEllipsis = true;

                TrackBar tb = new TrackBar();
                tb.Location = new Point(118, y);
                tb.Size = new Size(150, 30);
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
                lblVal.Location = new Point(272, y + 4);
                lblVal.Size = new Size(40, 20);
                tb.Tag = session;

                CheckBox chk = new CheckBox();
                chk.Text = "靜音";
                chk.ForeColor = Color.FromArgb(220, 220, 225);
                chk.Location = new Point(318, y + 3);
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
                    if (c is Label && c.Location.X == 272)
                    {
                        Control potentialTb = this.scrollPanel.GetChildAtPoint(new Point(123, c.Location.Y - 4));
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
            if (s.BlackoutMonitor >= 0 && s.BlackoutMonitor < Screen.AllScreens.Length)
            {
                targetScreen = Screen.AllScreens[s.BlackoutMonitor];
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
                string sText = string.Format("螢幕 {0}：{1}x{2} @ ({3},{4}){5}",
                    i + 1, scr.Bounds.Width, scr.Bounds.Height, scr.Bounds.X, scr.Bounds.Y,
                    scr.Primary ? "（主螢幕）" : "");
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
                    lblChimeSound.Text = tempChimeSoundPath;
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
                string st = engine.PlayPreview();
                lblChimeSound.Text = st;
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
                lblChimeSound.Text = tempChimeSoundPath;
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

    public string PlayPreview()
    {
        Play();
        return LastPlayStatus;
    }

    public string LastPlayStatus = "";

    private bool PlayCustomFile(string path, int volumePercent)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".wav")
        {
            try
            {
                if (currentPlayer != null)
                {
                    currentPlayer.Stop();
                    currentPlayer.Dispose();
                }
                currentPlayer = new SoundPlayer(path);
                currentPlayer.Play();
                return true;
            }
            catch
            {
                return false;
            }
        }
    
        mciSendString("close DeskConsoleMedia", IntPtr.Zero, 0, IntPtr.Zero);
    
        string openCmd = string.Format("open \"{0}\" alias DeskConsoleMedia", path);
        int openResult = mciSendString(openCmd, IntPtr.Zero, 0, IntPtr.Zero);
        if (openResult != 0)
        {
            openCmd = string.Format("open \"{0}\" type mpegvideo alias DeskConsoleMedia", path);
            openResult = mciSendString(openCmd, IntPtr.Zero, 0, IntPtr.Zero);
        }
    
        if (openResult != 0)
        {
            mciSendString("close DeskConsoleMedia", IntPtr.Zero, 0, IntPtr.Zero);
            return false;
        }
    
        int mciVolume = (int)((volumePercent / 100.0) * 1000);
        string volCmd = string.Format("setaudio DeskConsoleMedia volume to {0}", mciVolume);
        mciSendString(volCmd, IntPtr.Zero, 0, IntPtr.Zero);
    
        string playCmd = "play DeskConsoleMedia from 0";
        int playResult = mciSendString(playCmd, IntPtr.Zero, 0, IntPtr.Zero);
        if (playResult != 0)
        {
            mciSendString("close DeskConsoleMedia", IntPtr.Zero, 0, IntPtr.Zero);
            return false;
        }
    
        return true;
    }

    private void Play()
    {
        string path = settings != null ? settings.ChimeSoundPath : "";
        int volume = settings != null ? settings.ChimeVolume : 80;
        if (!string.IsNullOrEmpty(path))
        {
            if (!File.Exists(path))
            {
                LastPlayStatus = "音效檔不存在：" + path + "，改播預設鈴聲";
            }
            else if (PlayCustomFile(path, volume))
            {
                LastPlayStatus = "已播放自訂音效：" + Path.GetFileName(path);
                return;
            }
            else
            {
                LastPlayStatus = "自訂音效播放失敗：" + Path.GetFileName(path) + "，改播預設鈴聲";
            }
        }
        else
        {
            LastPlayStatus = "預設鈴聲";
        }
        PlayBell(volume);
    }

    public void PlayGentleAlert()
    {
        PlayBell(settings != null ? settings.ChimeVolume : 80);
    }

    private void PlayBell(int volume)
    {
        try
        {
            byte[] data = GenerateBellWavData(volume);
            if (data == null) return;
            if (currentPlayer != null) { currentPlayer.Stop(); currentPlayer.Dispose(); currentPlayer = null; }
            if (currentStream != null) { currentStream.Dispose(); currentStream = null; }
            currentStream = new MemoryStream(data);
            currentPlayer = new SoundPlayer(currentStream);
            currentPlayer.Play();
        }
        catch { }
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
