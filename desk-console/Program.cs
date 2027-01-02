// DeskConsole - 主控台：系統資訊 / 螢幕黑屏 / Dock 快捷列 / 整點報時 / 專注模式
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
    public string HotkeyDock = "Ctrl+Alt+K";
    public string HotkeyFocus = "Ctrl+Alt+F";

    public double Opacity = 0.88;
    public string DockSide = "Right"; // 舊版相容，同步自 DockEdge
    public int DockMonitor = -1; // -1=主螢幕，否則 Screen.AllScreens 索引
    public string DockEdge = "Right"; // Top/Bottom/Left/Right
    public int DockOffsetAlong = 0; // 沿邊微調 px
    public int DockOffsetEdge = 0; // 距邊距離 px
    public string DockAlign = "Center"; // Center/Start/End
    public int DockIconSize = 48;
    public bool DockMagnify = true;
    public int DockZoomSize = 72;
    public bool DockAutoHide = false;
    public double DockOpacity = 0.92;
    public bool DockTopmost = false; // false=桌面層，true=永遠最上層
    public bool DockLock = false; // 鎖定圖示不可拖曳排序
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
    public bool FocusPauseChime = true;
    public bool FocusHideDock = true;
    public bool FocusLaunchPrograms = false;
    public int FocusMinutes = 0;
    public bool FocusAutoExit = true;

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

    public string SettingsBackupPath()
    {
        try
        {
            string dir = Path.GetDirectoryName(SettingsPath());
            return Path.Combine(dir, "settings.bak");
        }
        catch
        {
            return "settings.bak";
        }
    }

    public void Load()
    {
        int recognized;
        Settings tmp = new Settings();
        if (TryParseFile(SettingsPath(), tmp, out recognized))
        {
            CopyFrom(tmp);
            return;
        }
        // settings.txt 不存在或損壞：嘗試從備份還原，避免使用者設定遺失
        Settings bak = new Settings();
        if (TryParseFile(SettingsBackupPath(), bak, out recognized))
        {
            CopyFrom(bak);
            ErrorLog.Stage("settings.txt 無法讀取，已從 settings.bak 還原設定（Dock 群組 " + Groups.Count + " 個）");
            try { File.Copy(SettingsBackupPath(), SettingsPath(), true); } catch { }
            return;
        }
        // 兩者皆無（首次啟動）：使用預設值
    }

    // 解析設定檔到 target；回傳是否成功（至少辨識到一個已知鍵），recognized 為辨識到的鍵數
    public bool TryParseFile(string path, Settings target, out int recognized)
    {
        recognized = 0;
        if (target == null || string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return false;
        }
        try
        {
            string[] lines = File.ReadAllLines(path);
            target.Groups = new List<ShortcutGroup>();
            target.FocusLaunchPaths = new List<string>();
            ShortcutGroup currentGroup = null;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line)) continue;
                int idx = line.IndexOf('=');
                if (idx < 0) continue;
                string key = line.Substring(0, idx).Trim().ToLowerInvariant();
                string val = line.Substring(idx + 1).Trim();
                bool matched = true;

                if (key == "hotkeysummon") target.HotkeySummon = val;
                else if (key == "hotkeyblackout") target.HotkeyBlackout = val;
                else if (key == "hotkeydock") target.HotkeyDock = val;
                else if (key == "hotkeyfocus") target.HotkeyFocus = val;
                else if (key == "opacity") double.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out target.Opacity);
                else if (key == "dockside") { target.DockSide = val; target.DockEdge = string.Compare(val, "left", StringComparison.OrdinalIgnoreCase) == 0 ? "Left" : "Right"; }
                else if (key == "dockmonitor") int.TryParse(val, out target.DockMonitor);
                else if (key == "dockedge") target.DockEdge = val;
                else if (key == "dockoffsetalong") int.TryParse(val, out target.DockOffsetAlong);
                else if (key == "dockoffsetedge") int.TryParse(val, out target.DockOffsetEdge);
                else if (key == "dockalign") target.DockAlign = val;
                else if (key == "dockiconsize") int.TryParse(val, out target.DockIconSize);
                else if (key == "dockmagnify") bool.TryParse(val, out target.DockMagnify);
                else if (key == "dockzoomsize") int.TryParse(val, out target.DockZoomSize);
                else if (key == "dockautohide") bool.TryParse(val, out target.DockAutoHide);
                else if (key == "dockopacity") double.TryParse(val, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out target.DockOpacity);
                else if (key == "docktopmost") bool.TryParse(val, out target.DockTopmost);
                else if (key == "docklock") bool.TryParse(val, out target.DockLock);
                else if (key == "blackoutmonitor") int.TryParse(val, out target.BlackoutMonitor);
                else if (key == "dockvisible") bool.TryParse(val, out target.DockVisible);
                else if (key == "minix") int.TryParse(val, out target.MiniX);
                else if (key == "miniy") int.TryParse(val, out target.MiniY);
                else if (key == "chimeenabled") bool.TryParse(val, out target.ChimeEnabled);
                else if (key == "chimehalfhour") bool.TryParse(val, out target.ChimeHalfHour);
                else if (key == "chimeallday") bool.TryParse(val, out target.ChimeAllDay);
                else if (key == "chimestart") target.ChimeStart = val;
                else if (key == "chimeend") target.ChimeEnd = val;
                else if (key == "chimesoundpath") target.ChimeSoundPath = val;
                else if (key == "chimevolume") int.TryParse(val, out target.ChimeVolume);
                else if (key == "focusblackout") bool.TryParse(val, out target.FocusBlackout);
                else if (key == "focuspausechime") bool.TryParse(val, out target.FocusPauseChime);
                else if (key == "focushidedock") bool.TryParse(val, out target.FocusHideDock);
                else if (key == "focuslaunchprograms") bool.TryParse(val, out target.FocusLaunchPrograms);
                else if (key == "focusminutes") int.TryParse(val, out target.FocusMinutes);
                else if (key == "focusautoexit") bool.TryParse(val, out target.FocusAutoExit);
                else if (key == "group")
                {
                    currentGroup = new ShortcutGroup();
                    currentGroup.Name = val;
                    target.Groups.Add(currentGroup);
                }
                else if (key == "grouppath")
                {
                    if (currentGroup != null) currentGroup.Paths.Add(val);
                }
                else if (key == "focuslaunch")
                {
                    target.FocusLaunchPaths.Add(val);
                }
                else matched = false;

                if (matched) recognized++;
            }
            if (target.Opacity < 0.2 || target.Opacity > 1.0 || double.IsNaN(target.Opacity)) target.Opacity = 0.88;
            if (target.ChimeVolume < 0) target.ChimeVolume = 0;
            if (target.ChimeVolume > 100) target.ChimeVolume = 100;
            if (target.DockIconSize < 24) target.DockIconSize = 24;
            if (target.DockIconSize > 96) target.DockIconSize = 96;
            if (target.DockZoomSize < target.DockIconSize) target.DockZoomSize = target.DockIconSize;
            if (target.DockZoomSize > 160) target.DockZoomSize = 160;
            if (target.DockOpacity < 0.2 || target.DockOpacity > 1.0 || double.IsNaN(target.DockOpacity)) target.DockOpacity = 0.92;
            if (target.DockEdge != "Top" && target.DockEdge != "Bottom" && target.DockEdge != "Left" && target.DockEdge != "Right") target.DockEdge = "Right";
            if (target.DockAlign != "Center" && target.DockAlign != "Start" && target.DockAlign != "End") target.DockAlign = "Center";
            target.DockSide = target.DockEdge;
            return recognized > 0;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("設定檔解析失敗：" + path, ex);
            return false;
        }
    }

    public void CopyFrom(Settings o)
    {
        if (o == null) return;
        HotkeySummon = o.HotkeySummon;
        HotkeyBlackout = o.HotkeyBlackout;
        HotkeyDock = o.HotkeyDock;
        HotkeyFocus = o.HotkeyFocus;
        Opacity = o.Opacity;
        DockSide = o.DockSide;
        DockMonitor = o.DockMonitor;
        DockEdge = o.DockEdge;
        DockOffsetAlong = o.DockOffsetAlong;
        DockOffsetEdge = o.DockOffsetEdge;
        DockAlign = o.DockAlign;
        DockIconSize = o.DockIconSize;
        DockMagnify = o.DockMagnify;
        DockZoomSize = o.DockZoomSize;
        DockAutoHide = o.DockAutoHide;
        DockOpacity = o.DockOpacity;
        DockTopmost = o.DockTopmost;
        DockLock = o.DockLock;
        BlackoutMonitor = o.BlackoutMonitor;
        DockVisible = o.DockVisible;
        MiniX = o.MiniX;
        MiniY = o.MiniY;
        ChimeEnabled = o.ChimeEnabled;
        ChimeHalfHour = o.ChimeHalfHour;
        ChimeAllDay = o.ChimeAllDay;
        ChimeStart = o.ChimeStart;
        ChimeEnd = o.ChimeEnd;
        ChimeSoundPath = o.ChimeSoundPath;
        ChimeVolume = o.ChimeVolume;
        FocusBlackout = o.FocusBlackout;
        FocusPauseChime = o.FocusPauseChime;
        FocusHideDock = o.FocusHideDock;
        FocusLaunchPrograms = o.FocusLaunchPrograms;
        FocusMinutes = o.FocusMinutes;
        FocusAutoExit = o.FocusAutoExit;
        FocusLaunchPaths = new List<string>(o.FocusLaunchPaths);
        Groups = new List<ShortcutGroup>();
        for (int i = 0; i < o.Groups.Count; i++)
        {
            ShortcutGroup g = new ShortcutGroup();
            g.Name = o.Groups[i].Name;
            g.Paths = new List<string>(o.Groups[i].Paths);
            Groups.Add(g);
        }
    }

    public bool ExportTo(string destPath)
    {
        try
        {
            Save();
            File.Copy(SettingsPath(), destPath, true);
            return true;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("匯出設定失敗", ex);
            return false;
        }
    }

    public bool ImportFrom(string srcPath)
    {
        int recognized;
        Settings tmp = new Settings();
        if (!TryParseFile(srcPath, tmp, out recognized))
        {
            return false;
        }
        try
        {
            string path = SettingsPath();
            if (File.Exists(path))
            {
                try { File.Copy(path, SettingsBackupPath(), true); } catch { }
            }
            File.Copy(srcPath, path, true);
            CopyFrom(tmp);
            return true;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("匯入設定失敗", ex);
            return false;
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
            lines.Add("hotkeyDock=" + HotkeyDock);
            lines.Add("hotkeyFocus=" + HotkeyFocus);
            lines.Add("opacity=" + Opacity.ToString(System.Globalization.CultureInfo.InvariantCulture));
            lines.Add("dockSide=" + DockEdge);
            lines.Add("dockMonitor=" + DockMonitor);
            lines.Add("dockEdge=" + DockEdge);
            lines.Add("dockOffsetAlong=" + DockOffsetAlong);
            lines.Add("dockOffsetEdge=" + DockOffsetEdge);
            lines.Add("dockAlign=" + DockAlign);
            lines.Add("dockIconSize=" + DockIconSize);
            lines.Add("dockMagnify=" + DockMagnify.ToString());
            lines.Add("dockZoomSize=" + DockZoomSize);
            lines.Add("dockAutoHide=" + DockAutoHide.ToString());
            lines.Add("dockOpacity=" + DockOpacity.ToString(System.Globalization.CultureInfo.InvariantCulture));
            lines.Add("dockTopmost=" + DockTopmost.ToString());
            lines.Add("dockLock=" + DockLock.ToString());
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
            lines.Add("focusPauseChime=" + FocusPauseChime.ToString());
            lines.Add("focusHideDock=" + FocusHideDock.ToString());
            lines.Add("focusLaunchPrograms=" + FocusLaunchPrograms.ToString());
            lines.Add("focusMinutes=" + FocusMinutes);
            lines.Add("focusAutoExit=" + FocusAutoExit.ToString());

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

            // 覆寫前先備份上一版設定，損壞時可從 settings.bak 還原
            try { if (File.Exists(path)) File.Copy(path, SettingsBackupPath(), true); } catch { }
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
                totalGB = (double)mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                usedGB = (double)(mem.ullTotalPhys - mem.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                percent = totalGB > 0 ? usedGB * 100.0 / totalGB : mem.dwMemoryLoad;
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
        public const string Version = "1.6";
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
                    if (a.StartsWith("--page=") || a == "--mini" || a.StartsWith("--settings") || a.StartsWith("--dock="))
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
        private Label lblDateMini;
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

            lblDateMini = new Label();
            lblDateMini.Font = Theme.F(11f, true);
            lblDateMini.ForeColor = Theme.TextMain;
            lblDateMini.Location = new Point(62, 14);
            lblDateMini.Size = new Size(150, 24);
            lblDateMini.Text = "";
            lblDateMini.BackColor = Theme.Card;
            SetupDragEvents(lblDateMini);
            cardPanel.Controls.Add(lblDateMini);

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

        public void UpdateInfo(string dateText, double cpu, double ram, string focusText, string chimeText)
        {
            if (lblDateMini != null) lblDateMini.Text = dateText;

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


    public static class HotkeyStatus
    {
        // key: summon/blackout/dock/focus ; value: 註冊是否成功（MainForm 填入，設定頁顯示）
        public static Dictionary<string, bool> Map = new Dictionary<string, bool>();
        public static string Describe(string key)
        {
            bool ok;
            if (Map.TryGetValue(key, out ok))
                return ok ? "已註冊" : "註冊失敗（可能被其他程式占用）";
            return "尚未註冊";
        }
    }

public class CpuMonitor
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out System.Runtime.InteropServices.ComTypes.FILETIME lpIdleTime, out System.Runtime.InteropServices.ComTypes.FILETIME lpKernelTime, out System.Runtime.InteropServices.ComTypes.FILETIME lpUserTime);

        private PerformanceCounter _counter;
        private bool _counterInitialized;
        private bool _counterFailed;
        private string _sourceName;
        private double _smoothed;
        private bool _hasSampled;

        private ulong _prevIdle;
        private ulong _prevKernel;
        private ulong _prevUser;
        private bool _hasSystemTimesPrev;

        public CpuMonitor()
        {
            // 先建立並預熱計數器，第一次 Sample()（約 1 秒後）才有真實區間值
            try
            {
                _counter = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total", true);
                _counter.NextValue();
                _counterInitialized = true;
                _sourceName = "Processor Utility";
            }
            catch
            {
                _counterFailed = true;
                _counter = null;
            }
        }

        public string SourceName
        {
            get
            {
                if (_sourceName == null)
                {
                    _sourceName = "GetSystemTimes";
                }
                return _sourceName;
            }
        }

        public double Sample()
        {
            double raw = 0.0;
            bool success = false;

            if (!_counterFailed)
            {
                try
                {
                    if (!_counterInitialized)
                    {
                        _counter = new PerformanceCounter("Processor Information", "% Processor Utility", "_Total", true);
                        _counter.NextValue();
                        _counterInitialized = true;
                        _sourceName = "Processor Utility";
                    }

                    if (_counterInitialized && _counter != null)
                    {
                        raw = _counter.NextValue();
                        if (raw < 0.0)
                        {
                            raw = 0.0;
                        }
                        if (raw > 100.0)
                        {
                            raw = 100.0;
                        }
                        success = true;
                    }
                }
                catch
                {
                    _counterFailed = true;
                    if (_counter != null)
                    {
                        try { _counter.Dispose(); } catch { }
                        _counter = null;
                    }
                }
            }

            if (!success)
            {
                _sourceName = "GetSystemTimes";
                if (TrySampleSystemTimes(out raw))
                {
                    success = true;
                }
                else
                {
                    if (!_hasSampled)
                    {
                        return 0.0;
                    }
                    return _smoothed;
                }
            }

            if (!_hasSampled)
            {
                _smoothed = raw;
                _hasSampled = true;
            }
            else
            {
                _smoothed = (_smoothed * 0.6) + (raw * 0.4);
            }

            if (_smoothed < 0.0)
            {
                _smoothed = 0.0;
            }
            if (_smoothed > 100.0)
            {
                _smoothed = 100.0;
            }

            return _smoothed;
        }

        private bool TrySampleSystemTimes(out double percent)
        {
            percent = 0.0;
            try
            {
                System.Runtime.InteropServices.ComTypes.FILETIME idleFt, kernelFt, userFt;
                if (!GetSystemTimes(out idleFt, out kernelFt, out userFt))
                {
                    return false;
                }

                ulong idle = ((ulong)(uint)idleFt.dwHighDateTime << 32) | (uint)idleFt.dwLowDateTime;
                ulong kernel = ((ulong)(uint)kernelFt.dwHighDateTime << 32) | (uint)kernelFt.dwLowDateTime;
                ulong user = ((ulong)(uint)userFt.dwHighDateTime << 32) | (uint)userFt.dwLowDateTime;

                if (!_hasSystemTimesPrev)
                {
                    _prevIdle = idle;
                    _prevKernel = kernel;
                    _prevUser = user;
                    _hasSystemTimesPrev = true;
                    return false;
                }

                ulong idleDelta = idle - _prevIdle;
                ulong kernelDelta = kernel - _prevKernel;
                ulong userDelta = user - _prevUser;

                _prevIdle = idle;
                _prevKernel = kernel;
                _prevUser = user;

                ulong totalKernelUser = kernelDelta + userDelta;
                if (idleDelta > totalKernelUser)
                {
                    return false;
                }

                ulong total = totalKernelUser;
                if (total == 0)
                {
                    return false;
                }

                ulong active = total - idleDelta;
                percent = (double)active * 100.0 / (double)total;

                if (percent < 0.0)
                {
                    percent = 0.0;
                }
                if (percent > 100.0)
                {
                    percent = 100.0;
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
    }

public static class WavVolume
{
    public static MemoryStream ScaleWavFile(string path, int volumePercent)
    {
        try
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
                return null;

            if (volumePercent < 0) volumePercent = 0;
            if (volumePercent > 100) volumePercent = 100;

            double scale = volumePercent / 100.0;

            byte[] fileBytes = File.ReadAllBytes(path);
            if (fileBytes.Length < 12)
                return null;

            MemoryStream source = new MemoryStream(fileBytes);
            BinaryReader reader = new BinaryReader(source);

            if (reader.ReadUInt32() != 0x46464952) // "RIFF"
                return null;

            uint fileSize = reader.ReadUInt32();
            if (reader.ReadUInt32() != 0x45564157) // "WAVE"
                return null;

            MemoryStream dest = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(dest);

            writer.Write(0x46464952);
            writer.Write(fileSize);
            writer.Write(0x45564157);

            ushort audioFormat = 0;
            ushort bitsPerSample = 0;
            bool extensiblePcm = false;
            bool fmtFound = false;
            bool dataFound = false;

            while (source.Position + 8 <= source.Length)
            {
                uint chunkId = reader.ReadUInt32();
                uint chunkSize = reader.ReadUInt32();
                long chunkDataPos = source.Position;

                if (source.Position + chunkSize > source.Length)
                    return null;

                if (chunkId == 0x20746D66) // "fmt "
                {
                    if (chunkSize < 16) return null;
                    audioFormat = reader.ReadUInt16();
                    reader.ReadUInt16(); // NumChannels
                    reader.ReadUInt32(); // SampleRate
                    reader.ReadUInt32(); // ByteRate
                    reader.ReadUInt16(); // BlockAlign
                    bitsPerSample = reader.ReadUInt16();

                    source.Position = chunkDataPos;
                    byte[] fmtData = reader.ReadBytes((int)chunkSize);
                    if (audioFormat == 0xFFFE && fmtData.Length >= 26 && fmtData[24] == 1 && fmtData[25] == 0)
                        extensiblePcm = true;

                    writer.Write(chunkId);
                    writer.Write(chunkSize);
                    writer.Write(fmtData);

                    fmtFound = true;
                }
                else if (chunkId == 0x61746164) // "data"
                {
                    if (!fmtFound) return null;
                    if (audioFormat != 1 && !extensiblePcm) return null; // PCM only

                    if (bitsPerSample != 8 && bitsPerSample != 16 && bitsPerSample != 24 && bitsPerSample != 32)
                        return null;

                    byte[] dataBytes = reader.ReadBytes((int)chunkSize);

                    ScaleData(dataBytes, bitsPerSample, scale);

                    writer.Write(chunkId);
                    writer.Write((uint)dataBytes.Length);
                    writer.Write(dataBytes);

                    dataFound = true;
                }
                else
                {
                    byte[] otherData = reader.ReadBytes((int)chunkSize);
                    writer.Write(chunkId);
                    writer.Write(chunkSize);
                    writer.Write(otherData);
                }

                if ((chunkSize % 2) != 0)
                {
                    if (source.Position < source.Length)
                    {
                        byte pad = reader.ReadByte();
                        writer.Write(pad);
                    }
                }
            }

            if (!fmtFound || !dataFound)
                return null;

            dest.Position = 0;
            return dest;
        }
        catch
        {
            return null;
        }
    }

    private static void ScaleData(byte[] data, ushort bitsPerSample, double scale)
    {
        int bytesPerSample = bitsPerSample / 8;
        int totalSamples = data.Length / bytesPerSample;

        for (int i = 0; i < totalSamples; i++)
        {
            int offset = i * bytesPerSample;

            if (bitsPerSample == 8)
            {
                int sample = data[offset] - 128;
                sample = (int)(sample * scale);
                data[offset] = (byte)(sample + 128);
            }
            else if (bitsPerSample == 16)
            {
                short sample = (short)(data[offset] | (data[offset + 1] << 8));
                int scaled = (int)(sample * scale);
                if (scaled > 32767) scaled = 32767;
                if (scaled < -32768) scaled = -32768;
                data[offset] = (byte)(scaled & 0xFF);
                data[offset + 1] = (byte)((scaled >> 8) & 0xFF);
            }
            else if (bitsPerSample == 24)
            {
                int sample = data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16);
                if ((sample & 0x800000) != 0)
                {
                    sample |= unchecked((int)0xFF000000);
                }
                long scaled = (long)(sample * scale);
                if (scaled > 8388607) scaled = 8388607;
                if (scaled < -8388608) scaled = -8388608;
                int intVal = (int)scaled;
                data[offset] = (byte)(intVal & 0xFF);
                data[offset + 1] = (byte)((intVal >> 8) & 0xFF);
                data[offset + 2] = (byte)((intVal >> 16) & 0xFF);
            }
            else if (bitsPerSample == 32)
            {
                int sample = data[offset] | (data[offset + 1] << 8) | (data[offset + 2] << 16) | (data[offset + 3] << 24);
                long scaled = (long)(sample * scale);
                if (scaled > 2147483647L) scaled = 2147483647L;
                if (scaled < -2147483648L) scaled = -2147483648L;
                int intVal = (int)scaled;
                data[offset] = (byte)(intVal & 0xFF);
                data[offset + 1] = (byte)((intVal >> 8) & 0xFF);
                data[offset + 2] = (byte)((intVal >> 16) & 0xFF);
                data[offset + 3] = (byte)((intVal >> 24) & 0xFF);
            }
        }
    }
}

public class MainForm : Form
{
    private Settings settings;
    private ChimeEngine chimeEngine;
    private DockForm dockForm;
    private CpuMonitor cpuMonitor = new CpuMonitor();

    private NotifyIcon trayIcon;
    private ContextMenuStrip trayMenu;
    private Timer timer;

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

    private long prevNetRecv = -1;
    private long prevNetSent = -1;
    private DateTime prevNetTime = DateTime.MinValue;

    private Panel pageHome;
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

    private const int HOTKEY_SUMMON = 1;
    private const int HOTKEY_BLACKOUT = 2;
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

        Label lblAppTitle = new Label();
        lblAppTitle.Text = "DeskConsole v" + AppInfo.Version;
        lblAppTitle.Font = Theme.F(11, true);
        lblAppTitle.ForeColor = Theme.Accent;
        lblAppTitle.Location = new System.Drawing.Point(16, 12);
        lblAppTitle.Size = new System.Drawing.Size(160, 24);
        lblAppTitle.BackColor = Theme.Bg;
        lblAppTitle.AutoSize = false;
        this.Controls.Add(lblAppTitle);

        lblDate = new Label();
        lblDate.Font = Theme.F(15, true);
        lblDate.BackColor = Theme.Bg;
        lblDate.ForeColor = Theme.TextMain;
        lblDate.Location = new System.Drawing.Point(16, 38);
        lblDate.Size = new System.Drawing.Size(320, 30);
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

        tabButtons = new Button[3];
        string[] tabNames = new string[] { "主控台", "專注", "設定" };
        int tabW = 440 / 3;
        for (int i = 0; i < 3; i++)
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
        pageFocus = CreatePagePanel();
        pageSettings = CreatePagePanel();

        BuildHomePage();
        BuildFocusPage();
        BuildSettingsPage();

        try { SetupTray(); ErrorLog.Stage("系統匣建立完成"); } catch (Exception ex) { ErrorLog.Write("系統匣建立失敗", ex); }
        ShowPage(0);
        this.ResumeLayout(true);
        lblAppTitle.BringToFront();
        lblDate.BringToFront();
        btnSettings.BringToFront();
    }

    private Panel CreatePagePanel()
    {
        Panel p = new Panel();
        p.Location = new System.Drawing.Point(16, 76);
        p.Size = new System.Drawing.Size(408, 590);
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
        lblInfoDesc.Text = "• 黑屏其他螢幕、暫停報時、隱藏 Dock\n• 自動啟動指定程式\n• 可設定計時，時間到提醒並自動結束\n細項在設定視窗的專注分頁逐項開關";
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
        cardSetMain.Size = new System.Drawing.Size(408, 196);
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
        cardHotkey.Location = new System.Drawing.Point(0, 208);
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

        CardPanel cardBackup = new CardPanel();
        cardBackup.Location = new System.Drawing.Point(0, 400);
        cardBackup.Size = new System.Drawing.Size(408, 150);
        pageSettings.Controls.Add(cardBackup);

        Label lblBackupTitle = new Label();
        lblBackupTitle.Text = "設定備份";
        lblBackupTitle.Font = Theme.F(11, true);
        lblBackupTitle.ForeColor = Theme.TextMain;
        lblBackupTitle.Location = new System.Drawing.Point(16, 14);
        lblBackupTitle.Size = new System.Drawing.Size(376, 24);
        lblBackupTitle.AutoSize = false;
        cardBackup.Controls.Add(lblBackupTitle);

        Label lblBackupDesc = new Label();
        lblBackupDesc.Text = "設定（含 Dock 程式）存在 %AppData%\\DeskConsole\\settings.txt，與程式分開，更新 exe 不會遺失；每次儲存自動備份 settings.bak。";
        lblBackupDesc.Font = Theme.F(9, false);
        lblBackupDesc.ForeColor = Theme.TextSub;
        lblBackupDesc.Location = new System.Drawing.Point(16, 42);
        lblBackupDesc.Size = new System.Drawing.Size(376, 44);
        lblBackupDesc.AutoSize = false;
        cardBackup.Controls.Add(lblBackupDesc);

        Button btnExport = new Button();
        btnExport.Text = "匯出設定";
        btnExport.Font = Theme.F(11, true);
        btnExport.BackColor = Theme.Card;
        btnExport.ForeColor = Theme.TextMain;
        btnExport.FlatStyle = FlatStyle.Flat;
        btnExport.FlatAppearance.BorderColor = Theme.CardBorder;
        btnExport.Location = new System.Drawing.Point(16, 92);
        btnExport.Size = new System.Drawing.Size(184, 44);
        btnExport.Click += OnExportSettings;
        cardBackup.Controls.Add(btnExport);

        Button btnImport = new Button();
        btnImport.Text = "匯入設定";
        btnImport.Font = Theme.F(11, true);
        btnImport.BackColor = Theme.Card;
        btnImport.ForeColor = Theme.TextMain;
        btnImport.FlatStyle = FlatStyle.Flat;
        btnImport.FlatAppearance.BorderColor = Theme.CardBorder;
        btnImport.Location = new System.Drawing.Point(208, 92);
        btnImport.Size = new System.Drawing.Size(184, 44);
        btnImport.Click += OnImportSettings;
        cardBackup.Controls.Add(btnImport);
    }

    private void OnExportSettings(object sender, EventArgs e)
    {
        try
        {
            using (SaveFileDialog dlg = new SaveFileDialog())
            {
                dlg.Filter = "DeskConsole 設定檔 (*.txt)|*.txt|所有檔案 (*.*)|*.*";
                dlg.FileName = "DeskConsole-settings.txt";
                dlg.Title = "匯出設定";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                if (settings.ExportTo(dlg.FileName))
                {
                    MessageBox.Show(this, "設定已匯出到：\n" + dlg.FileName, "DeskConsole", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, "匯出失敗，請確認儲存位置可寫入。", "DeskConsole", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLog.Write("匯出設定例外", ex);
        }
    }

    private void OnImportSettings(object sender, EventArgs e)
    {
        try
        {
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Filter = "DeskConsole 設定檔 (*.txt)|*.txt|所有檔案 (*.*)|*.*";
                dlg.Title = "匯入設定";
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                DialogResult confirm = MessageBox.Show(this,
                    "匯入將取代目前設定（目前設定會自動備份為 settings.bak）。\n確定要匯入嗎？",
                    "DeskConsole", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes) return;
                if (settings.ImportFrom(dlg.FileName))
                {
                    OnSettingsSaved();
                    MessageBox.Show(this, "設定匯入完成，Dock 群組 " + settings.Groups.Count + " 個已載入。", "DeskConsole", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, "這個檔案不是有效的 DeskConsole 設定檔，目前設定未變更。", "DeskConsole", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
        catch (Exception ex)
        {
            ErrorLog.Write("匯入設定例外", ex);
        }
    }

    private void ShowPage(int index)
    {
        if (index < 0) index = 0;
        if (index > 2) index = 2;
        currentPage = index;
        pageHome.Visible = (index == 0);
        pageFocus.Visible = (index == 1);
        pageSettings.Visible = (index == 2);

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
        lblHint.Text = string.Format("召喚主控台 [{0}]（{1}）\n黑屏 [{2}]（{3}）\nDock 開關 [{4}]（{5}）\n專注模式 [{6}]（{7}）",
            settings.HotkeySummon, HotkeyStatus.Describe("summon"),
            settings.HotkeyBlackout, HotkeyStatus.Describe("blackout"),
            settings.HotkeyDock, HotkeyStatus.Describe("dock"),
            settings.HotkeyFocus, HotkeyStatus.Describe("focus"));
    }

    private void RegisterHotkeys()
    {
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_SUMMON); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_BLACKOUT); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_DOCK); } catch { }
        try { HotkeyHelper.UnregisterHotKey(this.Handle, HOTKEY_FOCUS); } catch { }

        HotkeyStatus.Map["summon"] = RegisterSingleHotkey(settings.HotkeySummon, HOTKEY_SUMMON, "召喚主控台");
        HotkeyStatus.Map["blackout"] = RegisterSingleHotkey(settings.HotkeyBlackout, HOTKEY_BLACKOUT, "黑屏");
        HotkeyStatus.Map["dock"] = RegisterSingleHotkey(settings.HotkeyDock, HOTKEY_DOCK, "Dock 開關");
        HotkeyStatus.Map["focus"] = RegisterSingleHotkey(settings.HotkeyFocus, HOTKEY_FOCUS, "專注模式");
        UpdateHintLabel();
    }

    private bool RegisterSingleHotkey(string text, int id, string name)
    {
        try
        {
            uint mod, vk;
            if (!HotkeyHelper.TryParse(text, out mod, out vk))
            {
                ErrorLog.Stage("快捷鍵解析失敗：" + name + " [" + text + "]");
                return false;
            }
            bool ok = HotkeyHelper.RegisterHotKey(this.Handle, id, mod, vk);
            if (!ok)
            {
                int err = System.Runtime.InteropServices.Marshal.GetLastWin32Error();
                ErrorLog.Stage("快捷鍵註冊失敗：" + name + " [" + text + "] Win32Error=" + err + "（可能被其他程式占用）");
            }
            return ok;
        }
        catch (Exception ex)
        {
            ErrorLog.Write("快捷鍵註冊例外：" + name, ex);
            return false;
        }
    }

    private void ShowFeedback(string msg)
    {
        try { trayIcon.ShowBalloonTip(1500, "DeskConsole", msg, ToolTipIcon.Info); } catch { }
        ErrorLog.Stage(msg);
    }

    protected override void WndProc(ref Message m)
    {
        const int WM_HOTKEY = 0x0312;
        if (m.Msg == WM_HOTKEY)
        {
            int id = m.WParam.ToInt32();
            if (id == HOTKEY_SUMMON) ToggleConsole();
            else if (id == HOTKEY_BLACKOUT) { Blackout.Toggle(settings); ShowFeedback(Blackout.LastDescription); }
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
            else if (arg.StartsWith("--settings="))
            {
                int n2 = 0;
                int.TryParse(arg.Substring(11), out n2);
                OpenSettings(n2);
            }
            else if (arg.StartsWith("--dock="))
            {
                string edge = arg.Substring(7);
                if (edge.Length > 0)
                    settings.DockEdge = char.ToUpperInvariant(edge[0]) + edge.Substring(1).ToLowerInvariant();
                settings.DockVisible = true;
                if (dockForm != null) { dockForm.ApplySettings(); dockForm.Show(); dockForm.BringToFront(); }
            }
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
                    delegate { Blackout.Toggle(settings); ShowFeedback(Blackout.LastDescription); },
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
            miniBlock.UpdateInfo(DateTime.Now.ToString("yyyy/MM/dd dddd"),
                lastCpu, lastRam,
                lblFocusStatus != null ? lblFocusStatus.Text : "",
                lblChimeStatus != null ? lblChimeStatus.Text : "");
        }
        catch { }
    }

    private void ToggleDock()
    {
        settings.DockVisible = !settings.DockVisible;
        if (dockForm != null)
        {
            if (settings.DockVisible)
            {
                try
                {
                    dockForm.ApplySettings();
                    dockForm.Show();
                    dockForm.BringToFront(); // 明確呼叫時先拉到前面確保看得見，之後回到設定層級
                    if (!settings.DockTopmost)
                    {
                        Timer t = new Timer();
                        t.Interval = 2000;
                        t.Tick += delegate { t.Stop(); t.Dispose(); try { if (dockForm != null && dockForm.Visible) NativeMethods.SendToBottom(dockForm); } catch { } };
                        t.Start();
                    }
                }
                catch { }
            }
            else
            {
                try { dockForm.Hide(); } catch { }
            }
        }
        settings.Save();
        ShowFeedback(settings.DockVisible ? "Dock 已顯示（" + settings.DockEdge + "）" : "Dock 已隱藏");
    }

    private void OnBtnBlackout(object sender, EventArgs e)
    {
        Blackout.Toggle(settings);
        ShowFeedback(Blackout.LastDescription);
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


    private void OpenSettings()
    {
        OpenSettings(-1);
    }

    private void OpenSettings(int tabIndex)
    {
        try
        {
            SettingsForm sf = new SettingsForm(settings, new Action(OnSettingsSaved));
            if (tabIndex >= 0) sf.SelectTab(tabIndex);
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
        if (lblDate != null) lblDate.Text = now.ToString("yyyy/MM/dd dddd");

        double cpu = 0.0;
        try { cpu = cpuMonitor.Sample(); } catch { cpu = lastCpu; }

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
            ShowFeedback("專注模式已結束");
        }
        else
        {
            EnterFocus();
            ShowFeedback("專注模式已開始");
        }
    }

    private void EnterFocus()
    {
        focusActive = true;
        focusStart = DateTime.Now;
        focusAlerted = false;
        dockWasVisible = false;
        blackoutWasActiveByFocus = false;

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
                if (!settings.DockTopmost) NativeMethods.SendToBottom(dockForm);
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
        ShowFeedback(Blackout.LastDescription);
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

internal static class BlackoutNative
{
    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    public static extern int GetClassName(IntPtr hWnd, System
.Text.StringBuilder lpClassName, int nMaxCount);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public Rectangle ToRectangle()
        {
            return new Rectangle(Left, Top, Right - Left, Bottom - Top);
        }
    }

    public static bool IsDesktopShell(IntPtr hWnd)
    {
        if (hWnd == IntPtr.Zero)
        {
            return true;
        }

        System.Text.StringBuilder sb = new System.Text.StringBuilder(256);
        if (GetClassName(hWnd, sb, sb.Capacity) > 0)
        {
            string className = sb.ToString();
            if (className == "Progman" || className == "WorkerW" || className == "Shell_TrayWnd")
            {
                return true;
            }
        }
        return false;
    }
}

public static class Blackout
{
    private static BlackoutForm currentForm;
    private static string lastDescription = "黑屏已關閉";
    private static Timer testTimer;

    public static bool IsActive
    {
        get { return currentForm != null && !currentForm.IsDisposed; }
    }

    public static string LastDescription
    {
        get { return lastDescription; }
        private set { lastDescription = value; }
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
        try
        {
            HideIfShown();

            Screen[] screens = Screen.AllScreens;
            if (screens == null || screens.Length == 0)
            {
                LastDescription = "黑屏失敗：找不到任何螢幕";
                ErrorLog.Stage(LastDescription);
                return;
            }

            int length = screens.Length;
            Rectangle[] bounds = new Rectangle[length];
            bool[] primary = new bool[length];
            for (int i = 0; i < length; i++)
            {
                bounds[i] = screens[i].Bounds;
                primary[i] = screens[i].Primary;
            }

            IntPtr fgHwnd = BlackoutNative.GetForegroundWindow();
            Rectangle? fgRect = null;
            if (!BlackoutNative.IsDesktopShell(fgHwnd))
            {
                BlackoutNative.RECT nativeRect;
                if (BlackoutNative.GetWindowRect(fgHwnd, out nativeRect))
                {
                    fgRect = nativeRect.ToRectangle();
                }
            }

            int setting = (s != null) ? s.BlackoutMonitor : -1;
            int chosenIndex = ChooseScreenIndex(bounds, primary, setting, fgRect);

            if (chosenIndex < 0 || chosenIndex >= length)
            {
                chosenIndex = 0;
            }

            string modeStr = (setting >= 0) ? ("固定螢幕 " + setting) : "自動模式";
            string fgStr = fgRect.HasValue ? ("前景視窗 " + fgRect.Value.ToString()) : "無前景視窗";
            ErrorLog.Stage("黑屏啟動 - 模式: " + modeStr + ", 選中索引: " + chosenIndex + ", 前景: " + fgStr);

            Rectangle targetBounds = bounds[chosenIndex];
            currentForm = new BlackoutForm(targetBounds);
            currentForm.FormClosed += delegate(object sender, FormClosedEventArgs e)
            {
                currentForm = null;
                LastDescription = "黑屏已關閉";
            };

            currentForm.Show();

            Screen chosenScreen = screens[chosenIndex];
            LastDescription = "黑屏：螢幕 " + (chosenIndex + 1) + "（" + chosenScreen.Bounds.Width + "x" + chosenScreen.Bounds.Height + " @ (" + chosenScreen.Bounds.X + "," + chosenScreen.Bounds.Y + "）";
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Blackout.ShowForFocus 發生例外", ex);
            LastDescription = "黑屏失敗：" + ex.Message;
            currentForm = null;
        }
    }

    public static void HideIfShown()
    {
        try
        {
            if (testTimer != null)
            {
                testTimer.Stop();
                testTimer.Dispose();
                testTimer = null;
            }

            if (IsActive)
            {
                currentForm.Close();
                currentForm = null;
            }
            LastDescription = "黑屏已關閉";
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Blackout.HideIfShown 發生例外", ex);
            LastDescription = "黑屏關閉失敗：" + ex.Message;
            currentForm = null;
        }
    }

    public static void TestShow(int monitorSetting)
    {
        try
        {
            HideIfShown();

            Settings tempSettings = new Settings();
            tempSettings.BlackoutMonitor = monitorSetting;

            ShowForFocus(tempSettings);

            testTimer = new Timer();
            testTimer.Interval = 3000;
            testTimer.Tick += delegate(object sender, EventArgs e)
            {
                if (testTimer != null)
                {
                    testTimer.Stop();
                    testTimer.Dispose();
                    testTimer = null;
                }
                HideIfShown();
            };
            testTimer.Start();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Blackout.TestShow 發生例外", ex);
            LastDescription = "測試黑屏失敗：" + ex.Message;
        }
    }

    public static int ChooseScreenIndex(Rectangle[] bounds, bool[] primary, int setting, Rectangle? fgRect)
    {
        if (bounds == null || bounds.Length == 0)
        {
            return -1;
        }

        int length = bounds.Length;

        if (setting >= 0 && setting < length)
        {
            return setting;
        }

        if (fgRect.HasValue)
        {
            Rectangle fg = fgRect.Value;
            int coveredIndex = -1;
            double maxCoverage = 0.0;

            for (int i = 0; i < length; i++)
            {
                Rectangle screenRect = bounds[i];
                Rectangle intersect = Rectangle.Intersect(fg, screenRect);
                if (intersect.Width > 0 && intersect.Height > 0)
                {
                    long intersectArea = (long)intersect.Width * intersect.Height;
                    long screenArea = (long)screenRect.Width * screenRect.Height;
                    double coverage = (double)intersectArea / screenArea;
                    if (coverage >= maxCoverage)
                    {
                        maxCoverage = coverage;
                        coveredIndex = i;
                    }
                }
            }

            if (coveredIndex >= 0 && maxCoverage >= 0.95)
            {
                for (int i = 0; i < length; i++)
                {
                    if (i != coveredIndex && !primary[i])
                    {
                        return i;
                    }
                }

                for (int i = 0; i < length; i++)
                {
                    if (i != coveredIndex)
                    {
                        return i;
                    }
                }

                return coveredIndex;
            }
        }

        for (int i = 0; i < length; i++)
        {
            if (!primary[i])
            {
                return i;
            }
        }

        return 0;
    }
}

public class BlackoutForm : Form
{
    private Rectangle targetBounds;
    private Label tipLabel;

    public BlackoutForm(Rectangle targetBounds)
    {
        this.targetBounds = targetBounds;
        this.StartPosition = FormStartPosition.Manual;
        this.FormBorderStyle = FormBorderStyle.None;
        this.TopMost = true;
        this.ShowInTaskbar = false;
        this.BackColor = Color.Black;
        this.KeyPreview = true;

        this.Location = targetBounds.Location;
        this.Size = targetBounds.Size;

        tipLabel = new Label();
        tipLabel.Text = "按 Esc、快捷鍵或雙擊滑鼠離開黑屏";
        tipLabel.ForeColor = Color.FromArgb(70, 70, 70);
        tipLabel.BackColor = Color.Transparent;
        tipLabel.Font = new Font("Microsoft JhengHei", 12f, FontStyle.Regular);
        tipLabel.AutoSize = true;
        tipLabel.DoubleClick += delegate(object sender, EventArgs e) { this.Close(); };

        this.Controls.Add(tipLabel);
        this.DoubleClick += delegate(object sender, EventArgs e) { this.Close(); };
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        this.Bounds = targetBounds;
        CenterTipLabel();
        this.Activate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        CenterTipLabel();
    }

    private void CenterTipLabel()
    {
        if (tipLabel != null)
        {
            int x = (this.ClientSize.Width - tipLabel.Width) / 2;
            int y = this.ClientSize.Height - tipLabel.Height - 40;
            tipLabel.Location = new Point(x > 0 ? x : 0, y > 0 ? y : 0);
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Escape)
        {
            this.Close();
        }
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
        private List<Button> iconButtons;
        private Button addButton;
        private Label emptyLabel;
        private ToolTip toolTip;
        private Timer animTimer;
        private Timer autoHideTimer;
        private Timer dragHoverTimer;

        private bool isMagnifying;
        private Dictionary<Button, float> iconSizes;
        private Dictionary<Button, float> targetSizes;
        private Dictionary<Button, Point> iconBasePositions;
        private Dictionary<Button, Point> iconTargetPositions;

        private bool isHiddenByAutoHide;
        private Rectangle visibleBounds;
        private Rectangle hiddenBounds;

        private Button draggedButton;
        private Point dragStartPoint;
        private bool isDragging;
        private bool suppressNextClick;
        private int originalDragIndex;

        private const int Spacing = 8;
        private const int PaddingSize = 10;
        private const int SliverSize = 3;

        public DockForm(Settings s)
        {
            this.settings = s;
            this.iconButtons = new List<Button>();
            this.iconSizes = new Dictionary<Button, float>();
            this.targetSizes = new Dictionary<Button, float>();
            this.iconBasePositions = new Dictionary<Button, Point>();
            this.iconTargetPositions = new Dictionary<Button, Point>();

            try
            {
                this.FormBorderStyle = FormBorderStyle.None;
                this.StartPosition = FormStartPosition.Manual;
                this.ShowInTaskbar = false;
                this.AllowDrop = true;
                this.BackColor = Color.FromArgb(30, 30, 34);
                this.DoubleBuffered = true;

                this.toolTip = new ToolTip();
                this.toolTip.AutoPopDelay = 10000;
                this.toolTip.InitialDelay = 500;
                this.toolTip.ReshowDelay = 100;

                this.emptyLabel = new Label();
                this.emptyLabel.Text = "拖放至此";
                this.emptyLabel.ForeColor = Color.Gray;
                this.emptyLabel.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
                this.emptyLabel.AutoSize = true;
                this.emptyLabel.Enabled = false;
                this.Controls.Add(this.emptyLabel);

                this.addButton = new Button();
                this.addButton.Text = "+";
                this.addButton.FlatStyle = FlatStyle.Flat;
                this.addButton.FlatAppearance.BorderSize = 0;
                this.addButton.ForeColor = Color.White;
                this.addButton.BackColor = Color.FromArgb(50, 50, 55);
                this.addButton.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
                this.addButton.Cursor = Cursors.Hand;
                this.addButton.Click += AddButton_Click;
                this.Controls.Add(this.addButton);

                this.animTimer = new Timer();
                this.animTimer.Interval = 15;
                this.animTimer.Tick += AnimTimer_Tick;
                this.animTimer.Start();

                this.autoHideTimer = new Timer();
                this.autoHideTimer.Interval = 600;
                this.autoHideTimer.Tick += AutoHideTimer_Tick;

                this.dragHoverTimer = new Timer();
                this.dragHoverTimer.Interval = 50;
                this.dragHoverTimer.Tick += DragHoverTimer_Tick;

                this.ApplySettings();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("DockForm constructor error", ex);
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                return cp;
            }
        }

        public void ApplySettings()
        {
            try
            {
                if (this.settings == null) return;

                this.Opacity = this.settings.DockOpacity;
                this.TopMost = this.settings.DockTopmost;
                this.isHiddenByAutoHide = false;

                if (!this.TopMost)
                {
                    NativeMethods.SendToBottom(this);
                }

                RebuildIcons();
                UpdateLayoutAndPosition();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("ApplySettings error", ex);
            }
        }

        private void RebuildIcons()
        {
            try
            {
                foreach (Button btn in this.iconButtons)
                {
                    this.Controls.Remove(btn);
                    if (btn.Image != null)
                    {
                        btn.Image.Dispose();
                    }
                    btn.Dispose();
                }
                this.iconButtons.Clear();
                this.iconSizes.Clear();
                this.targetSizes.Clear();
                this.iconBasePositions.Clear();
                this.iconTargetPositions.Clear();

                if (this.settings == null || this.settings.Groups == null) return;

                for (int i = 0; i < this.settings.Groups.Count; i++)
                {
                    ShortcutGroup g = this.settings.Groups[i];
                    Button btn = new Button();
                    btn.FlatStyle = FlatStyle.Flat;
                    btn.FlatAppearance.BorderSize = 0;
                    btn.Cursor = Cursors.Hand;
                    btn.Tag = g;
                    btn.BackColor = Color.Transparent;

                    Image img = ExtractGroupIcon(g);
                    btn.Image = img;

                    btn.MouseDown += IconBtn_MouseDown;
                    btn.MouseMove += IconBtn_MouseMove;
                    btn.MouseUp += IconBtn_MouseUp;
                    btn.MouseUp += IconBtn_MouseUpContext;
                    btn.Click += IconBtn_Click;
                    btn.Paint += IconBtn_Paint;
                    btn.AllowDrop = true;
                    btn.DragEnter += delegate(object s2, DragEventArgs e2) { OnDragEnter(e2); };
                    btn.DragDrop += delegate(object s2, DragEventArgs e2) { OnDragDrop(e2); };
                    btn.MouseEnter += delegate { if (!this.settings.DockMagnify) btn.BackColor = Color.FromArgb(62, 62, 66); };
                    btn.MouseLeave += delegate { btn.BackColor = Color.Transparent; };

                    UpdateToolTip(btn, g);

                    this.iconButtons.Add(btn);
                    this.Controls.Add(btn);

                    float baseSize = (float)this.settings.DockIconSize;
                    this.iconSizes[btn] = baseSize;
                    this.targetSizes[btn] = baseSize;
                }

                bool hasGroups = this.settings.Groups != null && this.settings.Groups.Count > 0;
                this.emptyLabel.Visible = !hasGroups;
                this.addButton.Visible = true;
                this.addButton.BringToFront();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("RebuildIcons error", ex);
            }
        }

        private Image ExtractGroupIcon(ShortcutGroup g)
        {
            int size = this.settings != null ? this.settings.DockIconSize : 48;
            if (g != null && g.Paths != null && g.Paths.Count > 0)
            {
                foreach (string path in g.Paths)
                {
                    try
                    {
                        if (File.Exists(path))
                        {
                            Icon ico = Icon.ExtractAssociatedIcon(path);
                            if (ico != null)
                            {
                                Bitmap bmp = new Bitmap(ico.ToBitmap(), new Size(size, size));
                                ico.Dispose();
                                return bmp;
                            }
                        }
                        else if (Directory.Exists(path))
                        {
                            Bitmap bmp = new Bitmap(SystemIcons.Application.ToBitmap(), new Size(size, size));
                            return bmp;
                        }
                    }
                    catch
                    {
                        // try next path
                    }
                }
            }

            try
            {
                Bitmap bmp = new Bitmap(SystemIcons.Application.ToBitmap(), new Size(size, size));
                return bmp;
            }
            catch
            {
                Bitmap bmp = new Bitmap(size, size);
                return bmp;
            }
        }

        private void UpdateToolTip(Button btn, ShortcutGroup g)
        {
            if (g == null) return;
            string tip = g.Name;
            if (g.Paths != null)
            {
                for (int i = 0; i < g.Paths.Count; i++)
                {
                    tip += "\n" + Path.GetFileName(g.Paths[i]);
                }
            }
            this.toolTip.SetToolTip(btn, tip);
        }

        private void UpdateLayoutAndPosition()
        {
            try
            {
                if (this.settings == null) return;

                Screen screen = GetTargetScreen();
                Rectangle wa = screen.WorkingArea;

                int iconSize = this.settings.DockIconSize;
                int count = this.iconButtons.Count;
                bool isVertical = this.settings.DockEdge == "Left" || this.settings.DockEdge == "Right";

                int totalLength = PaddingSize * 2 + count * iconSize + Math.Max(0, count - 1) * Spacing;
                if (count > 0)
                {
                    totalLength += Spacing + iconSize; // for add button
                }
                else
                {
                    totalLength += iconSize + 76; // add button + empty label
                }

                int thickness = iconSize + PaddingSize * 2;

                int winWidth = isVertical ? thickness : totalLength;
                int winHeight = isVertical ? totalLength : thickness;

                int x = wa.X;
                int y = wa.Y;

                string align = this.settings.DockAlign;
                if (string.IsNullOrEmpty(align)) align = "Center";

                if (isVertical)
                {
                    if (align == "Start")
                    {
                        y = wa.Y;
                    }
                    else if (align == "End")
                    {
                        y = wa.Bottom - winHeight;
                    }
                    else
                    {
                        y = wa.Y + (wa.Height - winHeight) / 2;
                    }
                    y += this.settings.DockOffsetAlong;

                    if (this.settings.DockEdge == "Left")
                    {
                        x = wa.X + this.settings.DockOffsetEdge;
                    }
                    else
                    {
                        x = wa.Right - winWidth - this.settings.DockOffsetEdge;
                    }
                }
                else
                {
                    if (align == "Start")
                    {
                        x = wa.X;
                    }
                    else if (align == "End")
                    {
                        x = wa.Right - winWidth;
                    }
                    else
                    {
                        x = wa.X + (wa.Width - winWidth) / 2;
                    }
                    x += this.settings.DockOffsetAlong;

                    if (this.settings.DockEdge == "Top")
                    {
                        y = wa.Y + this.settings.DockOffsetEdge;
                    }
                    else
                    {
                        y = wa.Bottom - winHeight - this.settings.DockOffsetEdge;
                    }
                }

                this.visibleBounds = new Rectangle(x, y, winWidth, winHeight);
                this.hiddenBounds = ComputeHiddenBounds(this.visibleBounds, wa, this.settings.DockEdge);

                if (!this.isHiddenByAutoHide)
                {
                    this.Bounds = this.visibleBounds;
                }
                else
                {
                    this.Bounds = this.hiddenBounds;
                }

                LayoutButtonsAndControls();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("UpdateLayoutAndPosition error", ex);
            }
        }

        private Rectangle ComputeHiddenBounds(Rectangle vis, Rectangle wa, string edge)
        {
            if (edge == "Top")
            {
                return new Rectangle(vis.X, wa.Top - vis.Height + SliverSize, vis.Width, vis.Height);
            }
            else if (edge == "Bottom")
            {
                return new Rectangle(vis.X, wa.Bottom - SliverSize, vis.Width, vis.Height);
            }
            else if (edge == "Left")
            {
                return new Rectangle(wa.Left - vis.Width + SliverSize, vis.Y, vis.Width, vis.Height);
            }
            else if (edge == "Right")
            {
                return new Rectangle(wa.Right - SliverSize, vis.Y, vis.Width, vis.Height);
            }
            return vis;
        }

        private Screen GetTargetScreen()
        {
            try
            {
                int monitor = this.settings.DockMonitor;
                if (monitor >= 0 && monitor < Screen.AllScreens.Length)
                {
                    return Screen.AllScreens[monitor];
                }
            }
            catch
            {
            }
            return Screen.PrimaryScreen;
        }

        private void LayoutButtonsAndControls()
        {
            bool isVertical = this.settings.DockEdge == "Left" || this.settings.DockEdge == "Right";
            int baseSize = this.settings.DockIconSize;
            int currentPos = PaddingSize;

            for (int i = 0; i < this.iconButtons.Count; i++)
            {
                Button btn = this.iconButtons[i];
                float currentSz = this.iconSizes.ContainsKey(btn) ? this.iconSizes[btn] : baseSize;

                int x = 0, y = 0;
                if (isVertical)
                {
                    x = (this.ClientSize.Width - (int)currentSz) / 2;
                    y = currentPos;
                }
                else
                {
                    x = currentPos;
                    y = (this.ClientSize.Height - (int)currentSz) / 2;
                }

                Point targetPt = new Point(x, y);
                this.iconBasePositions[btn] = targetPt;
                this.iconTargetPositions[btn] = targetPt;

                btn.Width = (int)currentSz;
                btn.Height = (int)currentSz;
                btn.Location = targetPt;

                currentPos += baseSize + Spacing;
            }

            // Add button
            int addSz = baseSize;
            int ax = 0, ay = 0;
            if (isVertical)
            {
                ax = (this.ClientSize.Width - addSz) / 2;
                ay = currentPos;
            }
            else
            {
                ax = currentPos;
                ay = (this.ClientSize.Height - addSz) / 2;
            }
            this.addButton.Width = addSz;
            this.addButton.Height = addSz;
            this.addButton.Location = new Point(ax, ay);

            // Empty label
            if (this.emptyLabel.Visible)
            {
                using (Graphics g = this.CreateGraphics())
                {
                    SizeF sz = g.MeasureString(this.emptyLabel.Text, this.emptyLabel.Font);
                    this.emptyLabel.Location = new Point((this.ClientSize.Width - (int)sz.Width) / 2, (this.ClientSize.Height - (int)sz.Height) / 2);
                }
            }
        }

        private void IconBtn_Paint(object sender, PaintEventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null) return;

            ShortcutGroup g = btn.Tag as ShortcutGroup;
            if (g != null && g.Paths != null && g.Paths.Count > 1)
            {
                string countStr = g.Paths.Count.ToString();
                using (Font badgeFont = new Font("Segoe UI", 8F, FontStyle.Bold))
                {
                    SizeF sz = e.Graphics.MeasureString(countStr, badgeFont);
                    Rectangle rect = new Rectangle(btn.Width - (int)sz.Width - 6, btn.Height - (int)sz.Height - 2, (int)sz.Width + 4, (int)sz.Height);
                    using (Brush bgBrush = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
                    {
                        e.Graphics.FillRectangle(bgBrush, rect);
                    }
                    using (Brush fgBrush = new SolidBrush(Color.White))
                    {
                        e.Graphics.DrawString(countStr, badgeFont, fgBrush, rect.X + 2, rect.Y);
                    }
                }
            }
        }

        private void AnimTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                if (this.settings == null) return;

                bool animating = false;
                float baseSize = (float)this.settings.DockIconSize;
                bool isVertical = this.settings.DockEdge == "Left" || this.settings.DockEdge == "Right";

                // Magnification calculation
                Point mouseScreen = Cursor.Position;
                Point mouseClient = this.PointToClient(mouseScreen);
                bool isInsideDock = this.ClientRectangle.Contains(mouseClient);

                if (this.settings.DockMagnify && isInsideDock && !this.isDragging)
                {
                    this.isMagnifying = true;
                    float zoomSize = (float)this.settings.DockZoomSize;
                    float influenceRadius = baseSize * 2.5f;

                    foreach (Button btn in this.iconButtons)
                    {
                        Point center = new Point(btn.Left + btn.Width / 2, btn.Top + btn.Height / 2);
                        float dist = (float)Math.Sqrt(Math.Pow(mouseClient.X - center.X, 2) + Math.Pow(mouseClient.Y - center.Y, 2));

                        float target = baseSize;
                        if (dist < influenceRadius)
                        {
                            float factor = (float)Math.Cos((dist / influenceRadius) * (Math.PI / 2));
                            target = baseSize + (zoomSize - baseSize) * Math.Max(0f, factor);
                        }
                        this.targetSizes[btn] = target;
                    }
                }
                else
                {
                    this.isMagnifying = false;
                    foreach (Button btn in this.iconButtons)
                    {
                        this.targetSizes[btn] = baseSize;
                    }
                }

                // Ease sizes and positions
                float maxCurrentSz = baseSize;
                foreach (Button btn in this.iconButtons)
                {
                    float cur = this.iconSizes[btn];
                    float tgt = this.targetSizes[btn];
                    if (Math.Abs(cur - tgt) > 0.1f)
                    {
                        cur += (tgt - cur) * 0.3f;
                        animating = true;
                    }
                    else
                    {
                        cur = tgt;
                    }
                    this.iconSizes[btn] = cur;
                    if (cur > maxCurrentSz) maxCurrentSz = cur;

                    btn.Width = (int)cur;
                    btn.Height = (int)cur;
                }

                // Re-flow positions dynamically based on zoomed sizes
                int currentPos = PaddingSize;
                int addSz = (int)baseSize;
                if (!animating && !this.isMagnifying && !this.isDragging)
                {
                    currentPos = PaddingSize + this.iconButtons.Count * ((int)baseSize + Spacing);
                }
                else
                {
                for (int i = 0; i < this.iconButtons.Count; i++)
                {
                    Button btn = this.iconButtons[i];
                    float curSz = this.iconSizes[btn];

                    int x = 0, y = 0;
                    if (isVertical)
                    {
                        x = (this.ClientSize.Width - (int)curSz) / 2;
                        y = currentPos;
                    }
                    else
                    {
                        x = currentPos;
                        y = (this.ClientSize.Height - (int)curSz) / 2;
                    }

                    btn.Location = new Point(x, y);
                    currentPos += (int)curSz + Spacing;
                }

                // Add button position
                int ax = 0, ay = 0;
                if (isVertical)
                {
                    ax = (this.ClientSize.Width - addSz) / 2;
                    ay = currentPos;
                }
                else
                {
                    ax = currentPos;
                    ay = (this.ClientSize.Height - addSz) / 2;
                }
                this.addButton.Location = new Point(ax, ay);
                }

                // Resize window thickness if magnification changes height/width away from screen edge
                if (this.isMagnifying || animating)
                {
                    int totalLength = currentPos + addSz + PaddingSize;
                    int thickness = (int)maxCurrentSz + PaddingSize * 2;

                    int winWidth = isVertical ? thickness : totalLength;
                    int winHeight = isVertical ? totalLength : thickness;

                    Rectangle wa = GetTargetScreen().WorkingArea;
                    int x = this.visibleBounds.X;
                    int y = this.visibleBounds.Y;
                    // 沿邊方向以原中心為錨點成長，垂直邊方向往螢幕內側成長
                    if (!isVertical)
                    {
                        int centerX = this.visibleBounds.X + this.visibleBounds.Width / 2;
                        x = centerX - winWidth / 2;
                        if (x < wa.Left) x = wa.Left;
                        if (x + winWidth > wa.Right) x = wa.Right - winWidth;
                        if (this.settings.DockEdge == "Bottom")
                            y = wa.Bottom - winHeight - this.settings.DockOffsetEdge;
                        else
                            y = wa.Top + this.settings.DockOffsetEdge;
                    }
                    else
                    {
                        int centerY = this.visibleBounds.Y + this.visibleBounds.Height / 2;
                        y = centerY - winHeight / 2;
                        if (y < wa.Top) y = wa.Top;
                        if (y + winHeight > wa.Bottom) y = wa.Bottom - winHeight;
                        if (this.settings.DockEdge == "Right")
                            x = wa.Right - winWidth - this.settings.DockOffsetEdge;
                        else
                            x = wa.Left + this.settings.DockOffsetEdge;
                    }

                    if (!this.isHiddenByAutoHide)
                    {
                        this.Bounds = new Rectangle(x, y, winWidth, winHeight);
                    }
                }

                // Auto-hide check
                if (this.settings.DockAutoHide && !this.isDragging)
                {
                    bool mouseOverWindow = this.Bounds.Contains(mouseScreen);
                    if (mouseOverWindow)
                    {
                        if (this.isHiddenByAutoHide)
                        {
                            this.isHiddenByAutoHide = false;
                            this.Bounds = this.visibleBounds;
                        }
                        this.autoHideTimer.Stop();
                    }
                    else
                    {
                        if (!this.isHiddenByAutoHide && !this.autoHideTimer.Enabled)
                        {
                            this.autoHideTimer.Start();
                        }
                    }
                }
                else if (!this.settings.DockAutoHide && this.isHiddenByAutoHide)
                {
                    this.isHiddenByAutoHide = false;
                    this.Bounds = this.visibleBounds;
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("AnimTimer_Tick error", ex);
            }
        }

        private void AutoHideTimer_Tick(object sender, EventArgs e)
        {
            this.autoHideTimer.Stop();
            try
            {
                if (this.settings != null && this.settings.DockAutoHide)
                {
                    Point mouseScreen = Cursor.Position;
                    if (!this.Bounds.Contains(mouseScreen))
                    {
                        this.isHiddenByAutoHide = true;
                        this.Bounds = this.hiddenBounds;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("AutoHideTimer_Tick error", ex);
            }
        }

        private void IconBtn_MouseDown(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button == MouseButtons.Left)
                {
                    Button btn = sender as Button;
                    if (btn != null && !(bool)this.settings.DockLock)
                    {
                        this.draggedButton = btn;
                        this.dragStartPoint = e.Location;
                        this.isDragging = false;
                        this.originalDragIndex = this.iconButtons.IndexOf(btn);
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("IconBtn_MouseDown error", ex);
            }
        }

        private void IconBtn_MouseMove(object sender, MouseEventArgs e)
        {
            try
            {
                if (this.draggedButton != null && e.Button == MouseButtons.Left)
                {
                    if (!this.isDragging)
                    {
                        if (Math.Abs(e.X - this.dragStartPoint.X) > 5 || Math.Abs(e.Y - this.dragStartPoint.Y) > 5)
                        {
                            this.isDragging = true;
                            this.dragHoverTimer.Start();
                        }
                    }

                    if (this.isDragging)
                    {
                        Point mouseScreen = Cursor.Position;
                        Point mouseClient = this.PointToClient(mouseScreen);

                        bool isVertical = this.settings.DockEdge == "Left" || this.settings.DockEdge == "Right";
                        int coord = isVertical ? mouseClient.Y : mouseClient.X;

                        int targetIndex = this.originalDragIndex;
                        for (int i = 0; i < this.iconButtons.Count; i++)
                        {
                            Button b = this.iconButtons[i];
                            int bCoord = isVertical ? (b.Top + b.Height / 2) : (b.Left + b.Width / 2);
                            if (coord < bCoord)
                            {
                                targetIndex = i;
                                break;
                            }
                            targetIndex = i;
                        }

                        if (targetIndex != this.originalDragIndex)
                        {
                            this.iconButtons.Remove(this.draggedButton);
                            if (targetIndex >= this.iconButtons.Count)
                            {
                                this.iconButtons.Add(this.draggedButton);
                            }
                            else
                            {
                                this.iconButtons.Insert(targetIndex, this.draggedButton);
                            }
                            this.originalDragIndex = targetIndex;
                            LayoutButtonsAndControls();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("IconBtn_MouseMove error", ex);
            }
        }

        private void IconBtn_MouseUp(object sender, MouseEventArgs e)
        {
            try
            {
                if (e.Button == MouseButtons.Left)
                {
                    if (this.isDragging)
                    {
                        this.dragHoverTimer.Stop();
                        this.isDragging = false;
                        this.suppressNextClick = true;
                        this.draggedButton = null;
                        SaveGroupsFromUI();
                        LayoutButtonsAndControls();
                    }
                    else
                    {
                        this.draggedButton = null;
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("IconBtn_MouseUp error", ex);
            }
        }

        private void DragHoverTimer_Tick(object sender, EventArgs e)
        {
            // Background drag handling if needed
        }

        private void IconBtn_Click(object sender, EventArgs e)
        {
            try
            {
                if (this.isDragging) return;
                if (this.suppressNextClick) { this.suppressNextClick = false; return; }

                Button btn = sender as Button;
                if (btn == null) return;

                ShortcutGroup g = btn.Tag as ShortcutGroup;
                if (g == null || g.Paths == null) return;

                List<string> errors = new List<string>();
                foreach (string path in g.Paths)
                {
                    try
                    {
                        if (File.Exists(path) || Directory.Exists(path))
                        {
                            ProcessStartInfo psi = new ProcessStartInfo(path);
                            psi.UseShellExecute = true;
                            Process.Start(psi);
                        }
                        else
                        {
                            errors.Add("找不到檔案或路徑: " + path);
                        }
                    }
                    catch (Exception ex)
                    {
                        errors.Add("無法啟動 " + path + ": " + ex.Message);
                    }
                }

                if (errors.Count > 0)
                {
                    MessageBox.Show(string.Join("\n", errors.ToArray()), "啟動錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("IconBtn_Click error", ex);
            }
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            if (e.Button == MouseButtons.Right)
            {
                ShowDockContextMenu(e.Location);
            }
        }

        private void ShowDockContextMenu(Point pt)
        {
            try
            {
                ContextMenu menu = new ContextMenu();
                MenuItem addMi = new MenuItem("新增應用程式...", delegate { AddButton_Click(null, EventArgs.Empty); });
                menu.MenuItems.Add(addMi);
                menu.Show(this, pt);
            }
            catch (Exception ex)
            {
                ErrorLog.Write("ShowDockContextMenu error", ex);
            }
        }

        private void IconBtn_MouseUpContext(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                Button btn = sender as Button;
                if (btn == null) return;

                ShortcutGroup g = btn.Tag as ShortcutGroup;
                if (g == null) return;

                ContextMenu menu = new ContextMenu();

                menu.MenuItems.Add(new MenuItem("開啟全部", delegate
                {
                    IconBtn_Click(btn, EventArgs.Empty);
                }));

                menu.MenuItems.Add(new MenuItem("編輯", delegate
                {
                    try
                    {
                        GroupEditForm editForm = new GroupEditForm(g, delegate
                        {
                            RebuildIcons();
                            UpdateLayoutAndPosition();
                            if (this.settings != null) this.settings.Save();
                        }, this.settings);
                        editForm.ShowDialog(this);
                    }
                    catch (Exception ex)
                    {
                        ErrorLog.Write("Edit group error", ex);
                    }
                }));

                if (g.Paths != null && g.Paths.Count > 0 && File.Exists(g.Paths[0]))
                {
                    menu.MenuItems.Add(new MenuItem("開啟檔案位置", delegate
                    {
                        try
                        {
                            string path = g.Paths[0];
                            Process.Start("explorer.exe", "/select,\"" + path + "\"");
                        }
                        catch (Exception ex)
                        {
                            ErrorLog.Write("Open file location error", ex);
                        }
                    }));
                }

                menu.MenuItems.Add(new MenuItem("移除", delegate
                {
                    try
                    {
                        if (this.settings != null && this.settings.Groups != null)
                        {
                            this.settings.Groups.Remove(g);
                            this.settings.Save();
                            RebuildIcons();
                            UpdateLayoutAndPosition();
                        }
                    }
                    catch (Exception ex)
                    {
                        ErrorLog.Write("Remove group error", ex);
                    }
                }));

                menu.Show(btn, e.Location);
            }
        }

        // Hook up right click to icon buttons
        private void AttachContextMenu(Button btn)
        {
            btn.MouseUp += IconBtn_MouseUpContext;
        }

        // Override button creation in RebuildIcons by updating subscription
        // We will inject AttachContextMenu inside RebuildIcons loop:
        // (Handled implicitly since we can just wire it when creating buttons)

        private void AddButton_Click(object sender, EventArgs e)
        {
            try
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Multiselect = true;
                    ofd.Title = "選擇要加入 Dock 的檔案";
                    if (ofd.ShowDialog(this) == DialogResult.OK && ofd.FileNames.Length > 0)
                    {
                        AddFilesAsGroup(new List<string>(ofd.FileNames));
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("AddButton_Click error", ex);
            }
        }

        private void AddFilesAsGroup(List<string> paths)
        {
            try
            {
                if (paths == null || paths.Count == 0) return;

                if (this.settings.Groups == null)
                {
                    this.settings.Groups = new List<ShortcutGroup>();
                }

                if (paths.Count == 1)
                {
                    string singlePath = paths[0];
                    foreach (ShortcutGroup existing in this.settings.Groups)
                    {
                        if (existing.Paths != null && existing.Paths.Count == 1 && existing.Paths[0].Equals(singlePath, StringComparison.OrdinalIgnoreCase))
                        {
                            return; // exact duplicate single skip
                        }
                    }
                }

                ShortcutGroup newGroup = new ShortcutGroup();
                newGroup.Paths = paths;
                try
                {
                    newGroup.Name = paths.Count > 1
                        ? Path.GetFileNameWithoutExtension(paths[0]) + " 等" + paths.Count.ToString() + "個"
                        : Path.GetFileNameWithoutExtension(paths[0]);
                }
                catch
                {
                    newGroup.Name = "捷徑群組";
                }

                this.settings.Groups.Add(newGroup);
                this.settings.Save();

                RebuildIcons();
                UpdateLayoutAndPosition();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("AddFilesAsGroup error", ex);
            }
        }

        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            if (drgevent.Data.GetDataPresent(DataFormats.FileDrop))
            {
                drgevent.Effect = DragDropEffects.Copy;
            }
            else
            {
                drgevent.Effect = DragDropEffects.None;
            }
        }

        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            try
            {
                if (drgevent.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = drgevent.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0)
                    {
                        AddFilesAsGroup(new List<string>(files));
                    }
                }
            }
            catch (Exception ex)
            {
                ErrorLog.Write("OnDragDrop error", ex);
            }
        }

        private void SaveGroupsFromUI()
        {
            try
            {
                if (this.settings == null) return;
                List<ShortcutGroup> newGroups = new List<ShortcutGroup>();
                foreach (Button btn in this.iconButtons)
                {
                    ShortcutGroup g = btn.Tag as ShortcutGroup;
                    if (g != null)
                    {
                        newGroups.Add(g);
                    }
                }
                this.settings.Groups = newGroups;
                this.settings.Save();
            }
            catch (Exception ex)
            {
                ErrorLog.Write("SaveGroupsFromUI error", ex);
            }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try
            {
                if (this.animTimer != null) { this.animTimer.Stop(); this.animTimer.Dispose(); }
                if (this.autoHideTimer != null) { this.autoHideTimer.Stop(); this.autoHideTimer.Dispose(); }
                if (this.dragHoverTimer != null) { this.dragHoverTimer.Stop(); this.dragHoverTimer.Dispose(); }
                if (this.toolTip != null) { this.toolTip.Dispose(); }
            }
            catch
            {
            }
            base.OnFormClosed(e);
        }
    }

    public class SettingsForm : Form
    {
        private Settings settings;
        private Action onSaved;

        private TextBox txtSummon;
        private TextBox txtBlackout;
        private TextBox txtDock;
        private TextBox txtFocus;
        private Label lblStatusSummon;
        private Label lblStatusBlackout;
        private Label lblStatusDock;
        private Label lblStatusFocus;
        private TabControl tabControl;

        private TrackBar tbOpacity;
        private Label lblOpacityVal;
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
        private CheckBox chkFocusPauseChime;
        private CheckBox chkFocusHideDock;
        private CheckBox chkFocusLaunchPrograms;
        private NumericUpDown numFocusMinutes;
        private CheckBox chkFocusAutoExit;
        private ListBox lstFocusLaunch;

        private uint modSummon, vkSummon;
        private uint modBlackout, vkBlackout;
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

            tabControl = new TabControl();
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

            TabPage tpDock = new TabPage("Dock");
            tpDock.BackColor = Color.FromArgb(37, 37, 38);
            tpDock.ForeColor = Color.White;
            BuildDockTab(tpDock);
            tabControl.TabPages.Add(tpDock);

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

        public void SelectTab(int index)
        {
            try
            {
                if (tabControl != null && index >= 0 && index < tabControl.TabPages.Count)
                    tabControl.SelectedIndex = index;
            }
            catch { }
        }

        private TextBox CreateHotkeyRow(TabPage tp, string labelText, int y, out uint modOut, out uint vkOut, string statusKey, out Label statusLabel)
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
                    else if (txt == txtDock) { modDock = m; vkDock = v; }
                    else if (txt == txtFocus) { modFocus = m; vkFocus = v; }
                }
            };
            tp.Controls.Add(txt);

            statusLabel = new Label();
            statusLabel.Text = HotkeyStatus.Describe(statusKey);
            statusLabel.Location = new Point(340, y);
            statusLabel.Size = new Size(130, 32);
            statusLabel.ForeColor = HotkeyStatus.Describe(statusKey) == "已註冊"
                ? Color.FromArgb(120, 220, 140) : Color.FromArgb(240, 150, 120);
            tp.Controls.Add(statusLabel);
            return txt;
        }

        private ComboBox cmbDockMonitor;
        private RadioButton radDockTop;
        private RadioButton radDockBottom;
        private RadioButton radDockLeft;
        private RadioButton radDockRight;
        private RadioButton radDockAlignCenter;
        private RadioButton radDockAlignStart;
        private RadioButton radDockAlignEnd;
        private NumericUpDown numDockOffsetAlong;
        private NumericUpDown numDockOffsetEdge;
        private TrackBar trkDockIconSize;
        private Label lblDockIconSizeVal;
        private CheckBox chkDockMagnify;
        private TrackBar trkDockZoomSize;
        private Label lblDockZoomSizeVal;
        private CheckBox chkDockAutoHide;
        private TrackBar trkDockOpacity;
        private Label lblDockOpacityVal;
        private RadioButton radDockNormal;
        private RadioButton radDockTopmost;
        private CheckBox chkDockLock;

        private void BuildDockTab(TabPage tp)
        {
            tp.BackColor = System.Drawing.Color.FromArgb(37, 37, 38);
            tp.AutoScroll = true;

            int y = 15;
            int left1 = 15;
            int left2 = 180;

            Label lblMonitor = new Label() { Text = "Dock 螢幕：", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            cmbDockMonitor = new ComboBox() { Location = new System.Drawing.Point(left2, y), Width = 260, DropDownStyle = ComboBoxStyle.DropDownList, BackColor = System.Drawing.Color.FromArgb(45, 45, 48), ForeColor = System.Drawing.Color.White };
            cmbDockMonitor.Items.Add("主螢幕");
            for (int i = 0; i < Screen.AllScreens.Length; i++)
            {
                Screen s = Screen.AllScreens[i];
                string primaryText = s.Primary ? "（主螢幕）" : "";
                cmbDockMonitor.Items.Add(string.Format("螢幕 {0}：{1}x{2} @ ({3},{4}){5}", i + 1, s.Bounds.Width, s.Bounds.Height, s.Bounds.X, s.Bounds.Y, primaryText));
            }
            tp.Controls.Add(lblMonitor);
            tp.Controls.Add(cmbDockMonitor);
            y += 35;

            Label lblEdge = new Label() { Text = "Dock 位置（邊）：", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            Panel pnlDockEdge = new Panel() { Location = new System.Drawing.Point(left2, y), Size = new System.Drawing.Size(280, 26), BackColor = System.Drawing.Color.FromArgb(37, 37, 38) };
            radDockTop = new RadioButton() { Text = "上", Location = new System.Drawing.Point(0, 0), AutoSize = false, Size = new System.Drawing.Size(55, 23), ForeColor = System.Drawing.Color.White };
            radDockBottom = new RadioButton() { Text = "下", Location = new System.Drawing.Point(55, 0), AutoSize = false, Size = new System.Drawing.Size(55, 23), ForeColor = System.Drawing.Color.White };
            radDockLeft = new RadioButton() { Text = "左", Location = new System.Drawing.Point(110, 0), AutoSize = false, Size = new System.Drawing.Size(55, 23), ForeColor = System.Drawing.Color.White };
            radDockRight = new RadioButton() { Text = "右", Location = new System.Drawing.Point(165, 0), AutoSize = false, Size = new System.Drawing.Size(55, 23), ForeColor = System.Drawing.Color.White };
            pnlDockEdge.Controls.Add(radDockTop);
            pnlDockEdge.Controls.Add(radDockBottom);
            pnlDockEdge.Controls.Add(radDockLeft);
            pnlDockEdge.Controls.Add(radDockRight);
            tp.Controls.Add(lblEdge);
            tp.Controls.Add(pnlDockEdge);
            y += 35;

            Label lblAlign = new Label() { Text = "對齊：", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            Panel pnlDockAlign = new Panel() { Location = new System.Drawing.Point(left2, y), Size = new System.Drawing.Size(280, 26), BackColor = System.Drawing.Color.FromArgb(37, 37, 38) };
            radDockAlignCenter = new RadioButton() { Text = "置中", Location = new System.Drawing.Point(0, 0), AutoSize = false, Size = new System.Drawing.Size(72, 23), ForeColor = System.Drawing.Color.White };
            radDockAlignStart = new RadioButton() { Text = "靠前", Location = new System.Drawing.Point(75, 0), AutoSize = false, Size = new System.Drawing.Size(72, 23), ForeColor = System.Drawing.Color.White };
            radDockAlignEnd = new RadioButton() { Text = "靠後", Location = new System.Drawing.Point(150, 0), AutoSize = false, Size = new System.Drawing.Size(72, 23), ForeColor = System.Drawing.Color.White };
            pnlDockAlign.Controls.Add(radDockAlignCenter);
            pnlDockAlign.Controls.Add(radDockAlignStart);
            pnlDockAlign.Controls.Add(radDockAlignEnd);
            tp.Controls.Add(lblAlign);
            tp.Controls.Add(pnlDockAlign);
            y += 35;

            Label lblOffsetAlong = new Label() { Text = "沿邊微調 (px)：", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            numDockOffsetAlong = new NumericUpDown() { Location = new System.Drawing.Point(left2, y), Width = 100, Minimum = -1000, Maximum = 1000, BackColor = System.Drawing.Color.FromArgb(45, 45, 48), ForeColor = System.Drawing.Color.White };
            tp.Controls.Add(lblOffsetAlong);
            tp.Controls.Add(numDockOffsetAlong);
            y += 35;

            Label lblOffsetEdge = new Label() { Text = "距邊距離 (px)：", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            numDockOffsetEdge = new NumericUpDown() { Location = new System.Drawing.Point(left2, y), Width = 100, Minimum = -50, Maximum = 200, BackColor = System.Drawing.Color.FromArgb(45, 45, 48), ForeColor = System.Drawing.Color.White };
            tp.Controls.Add(lblOffsetEdge);
            tp.Controls.Add(numDockOffsetEdge);
            y += 35;

            Label lblIconSize = new Label() { Text = "圖示大小：", Location = new System.Drawing.Point(left1, y + 5), AutoSize = true, ForeColor = System.Drawing.Color.White };
            trkDockIconSize = new TrackBar() { Location = new System.Drawing.Point(left2 - 5, y), Width = 200, Minimum = 24, Maximum = 96, TickFrequency = 8 };
            lblDockIconSizeVal = new Label() { Text = "24", Location = new System.Drawing.Point(left2 + 200, y + 5), AutoSize = true, ForeColor = System.Drawing.Color.White };
            trkDockIconSize.Scroll += delegate { lblDockIconSizeVal.Text = trkDockIconSize.Value.ToString(); };
            tp.Controls.Add(lblIconSize);
            tp.Controls.Add(trkDockIconSize);
            tp.Controls.Add(lblDockIconSizeVal);
            y += 45;

            chkDockMagnify = new CheckBox() { Text = "滑鼠放大效果", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            tp.Controls.Add(chkDockMagnify);
            y += 35;

            Label lblZoomSize = new Label() { Text = "放大尺寸：", Location = new System.Drawing.Point(left1, y + 5), AutoSize = true, ForeColor = System.Drawing.Color.White };
            trkDockZoomSize = new TrackBar() { Location = new System.Drawing.Point(left2 - 5, y), Width = 200, Minimum = 48, Maximum = 160, TickFrequency = 10 };
            lblDockZoomSizeVal = new Label() { Text = "48", Location = new System.Drawing.Point(left2 + 200, y + 5), AutoSize = true, ForeColor = System.Drawing.Color.White };
            trkDockZoomSize.Scroll += delegate { lblDockZoomSizeVal.Text = trkDockZoomSize.Value.ToString(); };
            tp.Controls.Add(lblZoomSize);
            tp.Controls.Add(trkDockZoomSize);
            tp.Controls.Add(lblDockZoomSizeVal);
            y += 45;

            chkDockAutoHide = new CheckBox() { Text = "自動隱藏（滑鼠離開縮到邊緣，碰邊緣滑出）", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            tp.Controls.Add(chkDockAutoHide);
            y += 35;

            Label lblOpacity = new Label() { Text = "Dock 不透明度：", Location = new System.Drawing.Point(left1, y + 5), AutoSize = true, ForeColor = System.Drawing.Color.White };
            trkDockOpacity = new TrackBar() { Location = new System.Drawing.Point(left2 - 5, y), Width = 200, Minimum = 30, Maximum = 100, TickFrequency = 10 };
            lblDockOpacityVal = new Label() { Text = "100%", Location = new System.Drawing.Point(left2 + 200, y + 5), AutoSize = true, ForeColor = System.Drawing.Color.White };
            trkDockOpacity.Scroll += delegate { lblDockOpacityVal.Text = trkDockOpacity.Value.ToString() + "%"; };
            tp.Controls.Add(lblOpacity);
            tp.Controls.Add(trkDockOpacity);
            tp.Controls.Add(lblDockOpacityVal);
            y += 45;

            Label lblLevel = new Label() { Text = "顯示層級：", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            Panel pnlDockLevel = new Panel() { Location = new System.Drawing.Point(left2, y), Size = new System.Drawing.Size(280, 52), BackColor = System.Drawing.Color.FromArgb(37, 37, 38) };
            radDockNormal = new RadioButton() { Text = "桌面層（可被程式擋住）", Location = new System.Drawing.Point(0, 0), AutoSize = true, ForeColor = System.Drawing.Color.White };
            radDockTopmost = new RadioButton() { Text = "永遠最上層", Location = new System.Drawing.Point(0, 25), AutoSize = true, ForeColor = System.Drawing.Color.White };
            pnlDockLevel.Controls.Add(radDockNormal);
            pnlDockLevel.Controls.Add(radDockTopmost);
            tp.Controls.Add(lblLevel);
            tp.Controls.Add(pnlDockLevel);
            y += 55;

            chkDockLock = new CheckBox() { Text = "鎖定圖示（不可拖曳排序）", Location = new System.Drawing.Point(left1, y + 3), AutoSize = true, ForeColor = System.Drawing.Color.White };
            tp.Controls.Add(chkDockLock);
        }

        private void LoadDockValues()
        {
            if (settings == null) return;

            cmbDockMonitor.SelectedIndex = Math.Max(0, Math.Min(cmbDockMonitor.Items.Count - 1, settings.DockMonitor + 1));

            string edge = settings.DockEdge != null ? settings.DockEdge.ToLower() : "bottom";
            if (edge == "top") radDockTop.Checked = true;
            else if (edge == "left") radDockLeft.Checked = true;
            else if (edge == "right") radDockRight.Checked = true;
            else radDockBottom.Checked = true;

            string align = settings.DockAlign != null ? settings.DockAlign.ToLower() : "center";
            if (align == "start") radDockAlignStart.Checked = true;
            else if (align == "end") radDockAlignEnd.Checked = true;
            else radDockAlignCenter.Checked = true;

            numDockOffsetAlong.Value = Math.Max(numDockOffsetAlong.Minimum, Math.Min(numDockOffsetAlong.Maximum, settings.DockOffsetAlong));
            numDockOffsetEdge.Value = Math.Max(numDockOffsetEdge.Minimum, Math.Min(numDockOffsetEdge.Maximum, settings.DockOffsetEdge));

            int iconSize = settings.DockIconSize < 24 ? 48 : settings.DockIconSize;
            trkDockIconSize.Value = Math.Max(trkDockIconSize.Minimum, Math.Min(trkDockIconSize.Maximum, iconSize));
            lblDockIconSizeVal.Text = trkDockIconSize.Value.ToString();

            chkDockMagnify.Checked = settings.DockMagnify;

            int zoomSize = settings.DockZoomSize < 48 ? 64 : settings.DockZoomSize;
            trkDockZoomSize.Value = Math.Max(trkDockZoomSize.Minimum, Math.Min(trkDockZoomSize.Maximum, zoomSize));
            lblDockZoomSizeVal.Text = trkDockZoomSize.Value.ToString();

            chkDockAutoHide.Checked = settings.DockAutoHide;

            int opacityVal = settings.DockOpacity <= 0 ? 100 : (int)(settings.DockOpacity * 100.0);
            trkDockOpacity.Value = Math.Max(trkDockOpacity.Minimum, Math.Min(trkDockOpacity.Maximum, opacityVal));
            lblDockOpacityVal.Text = trkDockOpacity.Value.ToString() + "%";

            if (settings.DockTopmost) radDockTopmost.Checked = true;
            else radDockNormal.Checked = true;

            chkDockLock.Checked = settings.DockLock;
        }

        private void PopulateDockSettings(Settings s)
        {
            if (s == null) return;

            s.DockMonitor = cmbDockMonitor.SelectedIndex - 1;

            if (radDockTop.Checked) s.DockEdge = "Top";
            else if (radDockLeft.Checked) s.DockEdge = "Left";
            else if (radDockRight.Checked) s.DockEdge = "Right";
            else s.DockEdge = "Bottom";

            if (radDockAlignStart.Checked) s.DockAlign = "Start";
            else if (radDockAlignEnd.Checked) s.DockAlign = "End";
            else s.DockAlign = "Center";

            s.DockOffsetAlong = (int)numDockOffsetAlong.Value;
            s.DockOffsetEdge = (int)numDockOffsetEdge.Value;
            s.DockIconSize = trkDockIconSize.Value;
            s.DockMagnify = chkDockMagnify.Checked;
            s.DockZoomSize = trkDockZoomSize.Value;
            s.DockAutoHide = chkDockAutoHide.Checked;
            s.DockOpacity = trkDockOpacity.Value / 100.0;
            s.DockTopmost = radDockTopmost.Checked;
            s.DockLock = chkDockLock.Checked;
        }

        private void BuildGeneralTab(TabPage tp)
        {
            int y = 15;
            txtSummon = CreateHotkeyRow(tp, "呼叫主控台：", y, out modSummon, out vkSummon, "summon", out lblStatusSummon); y += 35;
            txtBlackout = CreateHotkeyRow(tp, "黑屏切換：", y, out modBlackout, out vkBlackout, "blackout", out lblStatusBlackout); y += 35;
            txtDock = CreateHotkeyRow(tp, "Dock 開關：", y, out modDock, out vkDock, "dock", out lblStatusDock); y += 35;
            txtFocus = CreateHotkeyRow(tp, "專注模式：", y, out modFocus, out vkFocus, "focus", out lblStatusFocus); y += 30;

            Label lblHint = new Label();
            lblHint.Text = "提示：點選欄位後直接按下想要的組合鍵；右側為目前註冊狀態";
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
            y += 35;

            Button btnTestBlackout = new Button();
            btnTestBlackout.Text = "測試黑屏（3 秒）";
            btnTestBlackout.Location = new Point(150, y);
            btnTestBlackout.Size = new Size(150, 30);
            btnTestBlackout.BackColor = Color.FromArgb(45, 45, 48);
            btnTestBlackout.ForeColor = Color.White;
            btnTestBlackout.FlatStyle = FlatStyle.Flat;
            btnTestBlackout.Click += delegate
            {
                Blackout.TestShow(cmbMonitor.SelectedIndex - 1);
            };
            tp.Controls.Add(btnTestBlackout);

            Label lblTestHint = new Label();
            lblTestHint.Text = "依上方選擇黑屏 3 秒後自動還原";
            lblTestHint.Location = new Point(310, y + 6);
            lblTestHint.AutoSize = true;
            lblTestHint.ForeColor = Color.FromArgb(160, 160, 165);
            tp.Controls.Add(lblTestHint);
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

            chkFocusPauseChime = new CheckBox();
            chkFocusPauseChime.Location = new Point(180, y);
            chkFocusPauseChime.Text = "暫停報時";
            chkFocusPauseChime.AutoSize = true;
            chkFocusPauseChime.ForeColor = Color.White;
            tp.Controls.Add(chkFocusPauseChime);

            chkFocusHideDock = new CheckBox();
            chkFocusHideDock.Text = "隱藏 Dock";
            chkFocusHideDock.Location = new Point(20, y + 30);
            chkFocusHideDock.AutoSize = true;
            chkFocusHideDock.ForeColor = Color.White;
            tp.Controls.Add(chkFocusHideDock);
            y += 60;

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

            Label lblLPTitle = new Label();
            lblLPTitle.Text = "專注啟動程式：";
            lblLPTitle.Location = new Point(20, y);
            lblLPTitle.AutoSize = true;
            lblLPTitle.ForeColor = Color.White;
            tp.Controls.Add(lblLPTitle);
            y += 20;

            lstFocusLaunch = new ListBox();
            lstFocusLaunch.Location = new Point(20, y);
            lstFocusLaunch.Size = new Size(440, 110);
            lstFocusLaunch.BackColor = Color.FromArgb(45, 45, 48);
            lstFocusLaunch.ForeColor = Color.White;
            tp.Controls.Add(lstFocusLaunch);
            y += 115;

            Button btnAddLP = new Button();
            btnAddLP.Text = "新增程式";
            btnAddLP.Location = new Point(20, y - 1);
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
            btnRemLP.Text = "移除選取";
            btnRemLP.Location = new Point(125, y - 1);
            btnRemLP.Size = new Size(95, 26);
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
        }

        private void LoadValues()
        {
            txtSummon.Text = settings.HotkeySummon;
            HotkeyHelper.TryParse(settings.HotkeySummon, out modSummon, out vkSummon);

            txtBlackout.Text = settings.HotkeyBlackout;
            HotkeyHelper.TryParse(settings.HotkeyBlackout, out modBlackout, out vkBlackout);

            txtDock.Text = settings.HotkeyDock;
            HotkeyHelper.TryParse(settings.HotkeyDock, out modDock, out vkDock);

            txtFocus.Text = settings.HotkeyFocus;
            HotkeyHelper.TryParse(settings.HotkeyFocus, out modFocus, out vkFocus);

            int op = (int)(settings.Opacity * 100.0);
            if (op < 30) op = 30;
            if (op > 100) op = 100;
            tbOpacity.Value = op;
            lblOpacityVal.Text = op.ToString() + "%";

            LoadDockValues();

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
            chkFocusPauseChime.Checked = settings.FocusPauseChime;
            chkFocusHideDock.Checked = settings.FocusHideDock;
            chkFocusLaunchPrograms.Checked = settings.FocusLaunchPaths != null && settings.FocusLaunchPaths.Count > 0;
            numFocusMinutes.Value = settings.FocusMinutes;
            chkFocusAutoExit.Checked = settings.FocusAutoExit;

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
            s.HotkeyDock = txtDock.Text.Trim();
            s.HotkeyFocus = txtFocus.Text.Trim();

            s.Opacity = (double)tbOpacity.Value / 100.0;
            PopulateDockSettings(s);
            s.DockSide = s.DockEdge;
            s.BlackoutMonitor = cmbMonitor.SelectedIndex - 1;

            s.ChimeEnabled = chkChimeEnable.Checked;
            s.ChimeHalfHour = rbChimeHalf.Checked;
            s.ChimeAllDay = chkChimeAllDay.Checked;
            s.ChimeStart = dtpChimeStart.Value.ToString("HH:mm");
            s.ChimeEnd = dtpChimeEnd.Value.ToString("HH:mm");
            s.ChimeSoundPath = tempChimeSoundPath;
            s.ChimeVolume = tbChimeVol.Value;

            s.FocusBlackout = chkFocusBlackout.Checked;
            s.FocusPauseChime = chkFocusPauseChime.Checked;
            s.FocusHideDock = chkFocusHideDock.Checked;
            s.FocusLaunchPrograms = chkFocusLaunchPrograms.Checked;
            s.FocusMinutes = (int)numFocusMinutes.Value;
            s.FocusAutoExit = chkFocusAutoExit.Checked;

            s.FocusLaunchPaths = new List<string>();
            for (int i = 0; i < lstFocusLaunch.Items.Count; i++)
            {
                s.FocusLaunchPaths.Add(lstFocusLaunch.Items[i].ToString());
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(txtSummon.Text) || string.IsNullOrEmpty(txtBlackout.Text) ||
                string.IsNullOrEmpty(txtDock.Text) || string.IsNullOrEmpty(txtFocus.Text))
            {
                MessageBox.Show("所有快捷鍵欄位皆不可為空。", "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            List<string> keys = new List<string> { txtSummon.Text, txtBlackout.Text, txtDock.Text, txtFocus.Text };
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
                // SoundPlayer 無法調音量：先把 PCM 樣本依音量縮放再播，試聽與實際報時一致
                MemoryStream scaled = WavVolume.ScaleWavFile(path, volumePercent);
                if (scaled != null)
                {
                    if (currentPlayer != null)
                    {
                        currentPlayer.Stop();
                        currentPlayer.Dispose();
                        currentPlayer = null;
                    }
                    if (currentStream != null) { currentStream.Dispose(); currentStream = null; }
                    currentStream = scaled;
                    currentPlayer = new SoundPlayer(currentStream);
                    currentPlayer.Play();
                    return true;
                }
                // 非 PCM wav：落到下方 MCI + setaudio volume
            }
            catch
            {
                // 落到 MCI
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
                LastPlayStatus = "已播放自訂音效：" + Path.GetFileName(path) + "（音量 " + volume + "%）";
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
