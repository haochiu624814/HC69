using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Media;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using Microsoft.Win32;
using System.Threading;

namespace TimeChime
{
    static class Program
    {
        private static Mutex mutex = new Mutex(true, "TimeChime_SingleInstance_Mutex_9F8E7D6C");

        [STAThread]
        static void Main(string[] args)
        {
            if (!mutex.WaitOne(TimeSpan.Zero, true))
            {
                MessageBox.Show("整點報時已經在執行中", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool startTray = false;
            foreach (string arg in args)
            {
                if (arg != null && arg.Trim().ToLower() == "--tray")
                {
                    startTray = true;
                    break;
                }
            }

            Application.Run(new MainForm(startTray));
        }
    }

    public class MainForm : Form
    {
        private System.Windows.Forms.Timer mainTimer;
        private Label lblCurrentTime;
        private Label lblDate;
        private Label lblStatus;

        private CheckBox chkEnabled;
        private RadioButton radHourly;
        private RadioButton radHalfHourly;

        private CheckBox chkAllDay;
        private DateTimePicker dtpStart;
        private DateTimePicker dtpEnd;

        private Label lblSoundName;
        private Label lblSoundPath;
        private Button btnChooseSound;
        private Button btnDefaultSound;
        private Button btnTestSound;
        private TrackBar tbVolume;
        private Label lblVolumeVal;

        private CheckBox chkAutoStart;
        private CheckBox chkMinimizeToTray;
        private Label lblAutoSave;

        private NotifyIcon notifyIcon;
        private ContextMenuStrip trayMenu;
        private ToolStripMenuItem trayOpenItem;
        private ToolStripMenuItem trayToggleItem;
        private ToolStripMenuItem trayTestItem;
        private ToolStripMenuItem trayExitItem;

        private bool balloonShown = false;
        private string lastChimedKey = "";
        private int lastStatusMinute = -1;
        private string customSoundPath = "";
        private int volume = 80;
        private bool isEnabled = true;
        private bool halfHourMode = false;
        private bool allDay = false;
        private DateTime timeStart = new DateTime(2000, 1, 1, 8, 0, 0);
        private DateTime timeEnd = new DateTime(2000, 1, 1, 22, 0, 0);
        private bool minimizeToTray = true;

        private SoundPlayer defaultSoundPlayer;
        private MemoryStream defaultWavStream;

        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        private static extern int mciSendString(string command, IntPtr stringReturn, int returnLength, IntPtr hwndCallback);

        private string settingsPath;

        public MainForm(bool startHidden)
        {
            try
            {
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string dir = Path.Combine(appData, "TimeChime");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                settingsPath = Path.Combine(dir, "settings.txt");
            }
            catch
            {
                settingsPath = "settings.txt";
            }

            LoadSettings();
            InitializeComponentCustom();
            InitDefaultSound();
            UpdateTrayText();

            if (startHidden)
            {
                this.WindowState = FormWindowState.Minimized;
                this.ShowInTaskbar = false;
                this.Visible = false;
            }
        }

        private void InitializeComponentCustom()
        {
            this.SuspendLayout();

            this.Text = "整點報時";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.ClientSize = new System.Drawing.Size(540, 548);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Microsoft JhengHei", 11F, FontStyle.Regular, GraphicsUnit.Point, 134);
            this.AutoScaleDimensions = new SizeF(96F, 96F);
            this.AutoScaleMode = AutoScaleMode.Dpi;
            this.BackColor = Color.FromArgb(245, 247, 250);

            try
            {
                this.Icon = CreateBellIcon();
            }
            catch { }

            // Top Panel
            Panel pnlTop = new Panel();
            pnlTop.Location = new Point(15, 15);
            pnlTop.Size = new Size(510, 110);
            pnlTop.BackColor = Color.White;
            pnlTop.BorderStyle = BorderStyle.FixedSingle;
            this.Controls.Add(pnlTop);

            lblCurrentTime = new Label();
            lblCurrentTime.Font = new Font("Microsoft JhengHei", 30F, FontStyle.Bold, GraphicsUnit.Point, 134);
            lblCurrentTime.ForeColor = Color.FromArgb(40, 40, 40);
            lblCurrentTime.Location = new Point(10, 5);
            lblCurrentTime.Size = new Size(490, 60);
            lblCurrentTime.Text = DateTime.Now.ToString("HH:mm:ss");
            lblCurrentTime.TextAlign = ContentAlignment.MiddleCenter;
            pnlTop.Controls.Add(lblCurrentTime);

            lblDate = new Label();
            lblDate.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Regular, GraphicsUnit.Point, 134);
            lblDate.ForeColor = Color.DimGray;
            lblDate.Location = new Point(10, 62);
            lblDate.Size = new Size(490, 20);
            lblDate.TextAlign = ContentAlignment.MiddleCenter;
            pnlTop.Controls.Add(lblDate);

            lblStatus = new Label();
            lblStatus.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Bold, GraphicsUnit.Point, 134);
            lblStatus.ForeColor = Color.FromArgb(0, 102, 204);
            lblStatus.Location = new Point(10, 84);
            lblStatus.Size = new Size(490, 22);
            lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            pnlTop.Controls.Add(lblStatus);

            // Group 1: 報時設定
            GroupBox grpSettings = new GroupBox();
            grpSettings.Text = "報時設定";
            grpSettings.Location = new Point(15, 135);
            grpSettings.Size = new Size(510, 95);
            this.Controls.Add(grpSettings);

            chkEnabled = new CheckBox();
            chkEnabled.Text = "啟用報時";
            chkEnabled.Location = new Point(20, 28);
            chkEnabled.Size = new Size(120, 25);
            chkEnabled.Checked = isEnabled;
            chkEnabled.CheckedChanged += ChkEnabled_CheckedChanged;
            grpSettings.Controls.Add(chkEnabled);

            radHourly = new RadioButton();
            radHourly.Text = "只在整點報時";
            radHourly.Location = new Point(160, 28);
            radHourly.Size = new Size(150, 25);
            radHourly.Checked = !halfHourMode;
            radHourly.CheckedChanged += RadMode_CheckedChanged;
            grpSettings.Controls.Add(radHourly);

            radHalfHourly = new RadioButton();
            radHalfHourly.Text = "整點和半點都報時";
            radHalfHourly.Location = new Point(320, 28);
            radHalfHourly.Size = new Size(180, 25);
            radHalfHourly.Checked = halfHourMode;
            radHalfHourly.CheckedChanged += RadMode_CheckedChanged;
            grpSettings.Controls.Add(radHalfHourly);

            Label lblModeTip = new Label();
            lblModeTip.Text = "提示：到整點（或半點）時，會自動播放下方設定的音效。";
            lblModeTip.Font = new Font("Microsoft JhengHei", 9F, FontStyle.Italic, GraphicsUnit.Point, 134);
            lblModeTip.ForeColor = Color.Gray;
            lblModeTip.Location = new Point(20, 62);
            lblModeTip.Size = new Size(470, 20);
            grpSettings.Controls.Add(lblModeTip);

            // Group 2: 報時時段
            GroupBox grpPeriod = new GroupBox();
            grpPeriod.Text = "報時時段";
            grpPeriod.Location = new Point(15, 240);
            grpPeriod.Size = new Size(510, 125);
            this.Controls.Add(grpPeriod);

            chkAllDay = new CheckBox();
            chkAllDay.Text = "全天報時";
            chkAllDay.Location = new Point(20, 25);
            chkAllDay.Size = new Size(120, 25);
            chkAllDay.Checked = allDay;
            chkAllDay.CheckedChanged += ChkAllDay_CheckedChanged;
            grpPeriod.Controls.Add(chkAllDay);

            Label lblStart = new Label();
            lblStart.Text = "開始：";
            lblStart.Location = new Point(150, 27);
            lblStart.Size = new Size(55, 22);
            grpPeriod.Controls.Add(lblStart);

            dtpStart = new DateTimePicker();
            dtpStart.Format = DateTimePickerFormat.Custom;
            dtpStart.CustomFormat = "HH:mm";
            dtpStart.ShowUpDown = true;
            dtpStart.Location = new Point(205, 25);
            dtpStart.Size = new Size(80, 25);
            dtpStart.Value = timeStart;
            dtpStart.ValueChanged += Dtp_ValueChanged;
            grpPeriod.Controls.Add(dtpStart);

            Label lblEnd = new Label();
            lblEnd.Text = "結束：";
            lblEnd.Location = new Point(310, 27);
            lblEnd.Size = new Size(55, 22);
            grpPeriod.Controls.Add(lblEnd);

            dtpEnd = new DateTimePicker();
            dtpEnd.Format = DateTimePickerFormat.Custom;
            dtpEnd.CustomFormat = "HH:mm";
            dtpEnd.ShowUpDown = true;
            dtpEnd.Location = new Point(365, 25);
            dtpEnd.Size = new Size(80, 25);
            dtpEnd.Value = timeEnd;
            dtpEnd.ValueChanged += Dtp_ValueChanged;
            grpPeriod.Controls.Add(dtpEnd);

            dtpStart.Enabled = !allDay;
            dtpEnd.Enabled = !allDay;

            Label lblPeriodNote = new Label();
            lblPeriodNote.Text = "時段包含開始與結束時間；結束早於開始時視為跨午夜（例如 22:00–07:00）。";
            lblPeriodNote.Font = new Font("Microsoft JhengHei", 9F, FontStyle.Regular, GraphicsUnit.Point, 134);
            lblPeriodNote.ForeColor = Color.DimGray;
            lblPeriodNote.Location = new Point(20, 60);
            lblPeriodNote.Size = new Size(470, 50);
            grpPeriod.Controls.Add(lblPeriodNote);

            // Group 3: 報時音效
            GroupBox grpSound = new GroupBox();
            grpSound.Text = "報時音效";
            grpSound.Location = new Point(15, 375);
            grpSound.Size = new Size(510, 115);
            this.Controls.Add(grpSound);

            lblSoundName = new Label();
            lblSoundName.Text = string.IsNullOrEmpty(customSoundPath) ? "目前音效：預設鈴聲" : "目前音效：" + Path.GetFileName(customSoundPath);
            lblSoundName.Font = new Font("Microsoft JhengHei", 10F, FontStyle.Bold, GraphicsUnit.Point, 134);
            lblSoundName.Location = new Point(20, 25);
            lblSoundName.Size = new Size(470, 22);
            grpSound.Controls.Add(lblSoundName);

            lblSoundPath = new Label();
            lblSoundPath.Text = string.IsNullOrEmpty(customSoundPath) ? "使用內建合成雙音鈴聲" : customSoundPath;
            lblSoundPath.Font = new Font("Microsoft JhengHei", 8.5F, FontStyle.Regular, GraphicsUnit.Point, 134);
            lblSoundPath.ForeColor = Color.Gray;
            lblSoundPath.Location = new Point(20, 48);
            lblSoundPath.Size = new Size(470, 20);
            grpSound.Controls.Add(lblSoundPath);

            btnChooseSound = new Button();
            btnChooseSound.Text = "選擇音效";
            btnChooseSound.Location = new Point(20, 75);
            btnChooseSound.Size = new Size(110, 28);
            btnChooseSound.UseVisualStyleBackColor = true;
            btnChooseSound.Click += BtnChooseSound_Click;
            grpSound.Controls.Add(btnChooseSound);

            btnDefaultSound = new Button();
            btnDefaultSound.Text = "使用預設鈴聲";
            btnDefaultSound.Location = new Point(140, 75);
            btnDefaultSound.Size = new Size(110, 28);
            btnDefaultSound.UseVisualStyleBackColor = true;
            btnDefaultSound.Click += BtnDefaultSound_Click;
            grpSound.Controls.Add(btnDefaultSound);

            btnTestSound = new Button();
            btnTestSound.Text = "▶ 試聽";
            btnTestSound.Location = new Point(260, 75);
            btnTestSound.Size = new Size(80, 28);
            btnTestSound.UseVisualStyleBackColor = true;
            btnTestSound.Click += BtnTestSound_Click;
            grpSound.Controls.Add(btnTestSound);

            Label lblVolText = new Label();
            lblVolText.Text = "音量:";
            lblVolText.Location = new Point(355, 78);
            lblVolText.Size = new Size(45, 22);
            grpSound.Controls.Add(lblVolText);

            tbVolume = new TrackBar();
            tbVolume.Minimum = 0;
            tbVolume.Maximum = 100;
            tbVolume.Value = volume;
            tbVolume.TickStyle = TickStyle.None;
            tbVolume.Location = new Point(400, 72);
            tbVolume.Size = new Size(70, 30);
            tbVolume.Scroll += TbVolume_Scroll;
            grpSound.Controls.Add(tbVolume);

            lblVolumeVal = new Label();
            lblVolumeVal.Text = volume + "%";
            lblVolumeVal.Location = new Point(470, 78);
            lblVolumeVal.Size = new Size(35, 22);
            grpSound.Controls.Add(lblVolumeVal);

            // Options / Footer
            chkAutoStart = new CheckBox();
            chkAutoStart.Text = "開機時自動啟動";
            chkAutoStart.Location = new Point(20, 502);
            chkAutoStart.Size = new Size(160, 25);
            chkAutoStart.Checked = CheckAutoStartRegistry();
            chkAutoStart.CheckedChanged += ChkAutoStart_CheckedChanged;
            this.Controls.Add(chkAutoStart);

            chkMinimizeToTray = new CheckBox();
            chkMinimizeToTray.Text = "關閉視窗時縮小到系統匣";
            chkMinimizeToTray.Location = new Point(200, 502);
            chkMinimizeToTray.Size = new Size(210, 25);
            chkMinimizeToTray.Checked = minimizeToTray;
            chkMinimizeToTray.CheckedChanged += ChkMinimizeToTray_CheckedChanged;
            this.Controls.Add(chkMinimizeToTray);

            lblAutoSave = new Label();
            lblAutoSave.Text = "設定會自動儲存";
            lblAutoSave.Font = new Font("Microsoft JhengHei", 9F, FontStyle.Regular, GraphicsUnit.Point, 134);
            lblAutoSave.ForeColor = Color.Gray;
            lblAutoSave.Location = new Point(400, 505);
            lblAutoSave.Size = new Size(125, 20);
            lblAutoSave.TextAlign = ContentAlignment.TopRight;
            this.Controls.Add(lblAutoSave);

            // Tray Icon Setup
            trayMenu = new ContextMenuStrip();
            trayOpenItem = new ToolStripMenuItem("開啟視窗", null, (s, e) => RestoreWindow());
            trayToggleItem = new ToolStripMenuItem("停用報時", null, (s, e) => ToggleEnabledFromTray());
            trayTestItem = new ToolStripMenuItem("試聽音效", null, (s, e) => PlaySound());
            trayExitItem = new ToolStripMenuItem("結束", null, (s, e) => ExitApp());

            trayMenu.Items.Add(trayOpenItem);
            trayMenu.Items.Add(trayToggleItem);
            trayMenu.Items.Add(trayTestItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(trayExitItem);

            notifyIcon = new NotifyIcon();
            try { notifyIcon.Icon = CreateBellIcon(); } catch { notifyIcon.Icon = SystemIcons.Application; }
            notifyIcon.Text = "整點報時";
            notifyIcon.ContextMenuStrip = trayMenu;
            notifyIcon.Visible = true;
            notifyIcon.DoubleClick += (s, e) => RestoreWindow();

            // Timer
            mainTimer = new System.Windows.Forms.Timer();
            mainTimer.Interval = 250;
            mainTimer.Tick += MainTimer_Tick;
            mainTimer.Start();

            this.FormClosing += MainForm_FormClosing;
            this.Resize += MainForm_Resize;

            ApplyAllDayState();
            UpdateStatusLabel();

            this.ResumeLayout(false);
        }

        private void RestoreWindow()
        {
            this.Show();
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
            this.BringToFront();
        }

        private void ToggleEnabledFromTray()
        {
            chkEnabled.Checked = !chkEnabled.Checked;
        }

        private void ExitApp()
        {
            notifyIcon.Visible = false;
            Environment.Exit(0);
        }

        private void MainForm_Resize(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.Hide();
                this.ShowInTaskbar = false;
                if (!balloonShown)
                {
                    balloonShown = true;
                    notifyIcon.ShowBalloonTip(3000, "整點報時", "整點報時會在背景繼續運作", ToolTipIcon.Info);
                }
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && minimizeToTray)
            {
                e.Cancel = true;
                this.WindowState = FormWindowState.Minimized;
            }
            else
            {
                notifyIcon.Visible = false;
            }
        }

        private void InitDefaultSound()
        {
            try
            {
                defaultWavStream = CreateBellWavStream();
                defaultSoundPlayer = new SoundPlayer(defaultWavStream);
            }
            catch { }
        }

        private MemoryStream CreateBellWavStream()
        {
            // Generates a nice 16-bit PCM WAV (Two tone bell: 880Hz then 1318.5Hz)
            int sampleRate = 22050;
            double duration1 = 0.25;
            double duration2 = 0.35;
            int numSamples1 = (int)(sampleRate * duration1);
            int numSamples2 = (int)(sampleRate * duration2);
            int totalSamples = numSamples1 + numSamples2;

            MemoryStream ms = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(ms);

            writer.Write(new char[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + totalSamples * 2);
            writer.Write(new char[] { 'W', 'A', 'V', 'E' });
            writer.Write(new char[] { 'f', 'm', 't', ' ' });
            writer.Write(16); // PCM header size
            writer.Write((short)1); // Audio format (PCM)
            writer.Write((short)1); // Channels (Mono)
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2); // Byte rate
            writer.Write((short)2); // Block align
            writer.Write((short)16); // Bits per sample

            writer.Write(new char[] { 'd', 'a', 't', 'a' });
            writer.Write(totalSamples * 2);

            double f1 = 880.0;
            double f2 = 1318.5;

            for (int i = 0; i < numSamples1; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-4.0 * t);
                short sample = (short)(Math.Sin(2 * Math.PI * f1 * t) * env * 22000 * (volume / 100.0));
                writer.Write(sample);
            }

            for (int i = 0; i < numSamples2; i++)
            {
                double t = (double)i / sampleRate;
                double env = Math.Exp(-3.5 * t);
                short sample = (short)(Math.Sin(2 * Math.PI * f2 * t) * env * 22000 * (volume / 100.0));
                writer.Write(sample);
            }

            writer.Flush();
            ms.Seek(0, SeekOrigin.Begin);
            return ms;
        }

        private Icon CreateBellIcon()
        {
            Bitmap bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);

                // Background circle
                using (Brush br = new SolidBrush(Color.FromArgb(0, 102, 204)))
                {
                    g.FillEllipse(br, 1, 1, 30, 30);
                }

                // Clock hands / simple bell shape
                using (Pen p = new Pen(Color.White, 2))
                {
                    g.DrawEllipse(p, 6, 6, 20, 20);
                    g.DrawLine(p, 16, 10, 16, 16);
                    g.DrawLine(p, 16, 16, 21, 19);
                }
            }
            IntPtr hIcon = bmp.GetHicon();
            return Icon.FromHandle(hIcon);
        }

        private void MainTimer_Tick(object sender, EventArgs e)
        {
            DateTime now = DateTime.Now;
            lblCurrentTime.Text = now.ToString("HH:mm:ss");
            lblDate.Text = now.ToString("yyyy年MM月dd日 dddd", new System.Globalization.CultureInfo("zh-TW"));

            if (now.Minute != lastStatusMinute)
            {
                lastStatusMinute = now.Minute;
                UpdateStatusLabel();
            }
            CheckAndChime(now);
        }

        private void CheckAndChime(DateTime now)
        {
            if (!isEnabled) return;

            int minute = now.Minute;
            int second = now.Second;

            bool isTargetMinute = (minute == 0) || (halfHourMode && minute == 30);
            if (!isTargetMinute || second >= 3) return;

            if (!IsWithinPeriod(now)) return;

            string key = now.ToString("yyyyMMddHHmm");
            if (key == lastChimedKey) return;

            lastChimedKey = key;
            PlaySound();
        }

        private bool IsWithinPeriod(DateTime dt)
        {
            if (allDay) return true;

            int curM = dt.Hour * 60 + dt.Minute;
            int startM = timeStart.Hour * 60 + timeStart.Minute;
            int endM = timeEnd.Hour * 60 + timeEnd.Minute;

            if (startM == endM) return true; // Treat as all day if equal

            if (startM < endM)
            {
                return curM >= startM && curM <= endM;
            }
            else
            {
                // Overnight wrap e.g. 22:00 to 07:00
                return curM >= startM || curM <= endM;
            }
        }

        private void PlaySound()
        {
            try
            {
                if (!string.IsNullOrEmpty(customSoundPath) && File.Exists(customSoundPath))
                {
                    int mciVol = volume * 10; // 0 to 1000
                    string ext = Path.GetExtension(customSoundPath).ToLower();
                    string alias = "TimeChimeMedia";
                    mciSendString("close " + alias, IntPtr.Zero, 0, IntPtr.Zero);
                    string cmd = string.Format("open \"{0}\" type mpegvideo alias {1}", customSoundPath, alias);
                    if (ext == ".wav")
                    {
                        cmd = string.Format("open \"{0}\" type waveaudio alias {1}", customSoundPath, alias);
                    }
                    int res = mciSendString(cmd, IntPtr.Zero, 0, IntPtr.Zero);
                    if (res == 0)
                    {
                        mciSendString(string.Format("setaudio {0} volume to {1}", alias, mciVol), IntPtr.Zero, 0, IntPtr.Zero);
                        mciSendString(string.Format("play {0}", alias), IntPtr.Zero, 0, IntPtr.Zero);
                        return;
                    }
                }
            }
            catch { }

            // Fallback to default synthesized bell
            try
            {
                if (defaultWavStream != null)
                {
                    defaultWavStream.Dispose();
                }
                defaultWavStream = CreateBellWavStream();
                if (defaultSoundPlayer != null)
                {
                    defaultSoundPlayer.Dispose();
                }
                defaultSoundPlayer = new SoundPlayer(defaultWavStream);
                defaultSoundPlayer.Play();
            }
            catch { }
        }

        private void UpdateStatusLabel()
        {
            if (!isEnabled)
            {
                lblStatus.Text = "狀態：已停用報時";
                UpdateTrayText();
                return;
            }

            DateTime next = CalculateNextChimeTime(DateTime.Now);
            if (next == DateTime.MinValue)
            {
                lblStatus.Text = "狀態：不在報時時段內";
            }
            else
            {
                string dayStr = "今天";
                if (next.Date > DateTime.Today)
                {
                    if (next.Date == DateTime.Today.AddDays(1)) dayStr = "明天";
                    else dayStr = next.ToString("MM/dd");
                }
                lblStatus.Text = string.Format("下次報時：{0} {1:HH:mm}", dayStr, next);
            }
            UpdateTrayText();
        }

        private void UpdateTrayText()
        {
            if (trayToggleItem != null)
            {
                trayToggleItem.Text = isEnabled ? "停用報時" : "啟用報時";
            }
            if (notifyIcon != null)
            {
                string status = isEnabled ? "啟用中" : "已停用";
                notifyIcon.Text = string.Format("整點報時 ({0})", status);
            }
        }

        private DateTime CalculateNextChimeTime(DateTime fromTime)
        {
            // Scan minute by minute up to 48 hours
            DateTime scan = new DateTime(fromTime.Year, fromTime.Month, fromTime.Day, fromTime.Hour, fromTime.Minute, 0).AddMinutes(1);
            for (int i = 0; i < 48 * 60; i++)
            {
                int m = scan.Minute;
                bool matchMinute = (m == 0) || (halfHourMode && m == 30);
                if (matchMinute && IsWithinPeriod(scan))
                {
                    return scan;
                }
                scan = scan.AddMinutes(1);
            }
            return DateTime.MinValue;
        }

        // Event Handlers for Controls
        private void ChkEnabled_CheckedChanged(object sender, EventArgs e)
        {
            isEnabled = chkEnabled.Checked;
            UpdateStatusLabel();
            SaveSettings();
        }

        private void RadMode_CheckedChanged(object sender, EventArgs e)
        {
            if (radHalfHourly.Checked) halfHourMode = true;
            else halfHourMode = false;
            UpdateStatusLabel();
            SaveSettings();
        }

        private void ChkAllDay_CheckedChanged(object sender, EventArgs e)
        {
            allDay = chkAllDay.Checked;
            ApplyAllDayState();
            UpdateStatusLabel();
            SaveSettings();
        }

        private void ApplyAllDayState()
        {
            if (dtpStart != null && dtpEnd != null)
            {
                dtpStart.Enabled = !allDay;
                dtpEnd.Enabled = !allDay;
            }
        }

        private void Dtp_ValueChanged(object sender, EventArgs e)
        {
            timeStart = dtpStart.Value;
            timeEnd = dtpEnd.Value;
            UpdateStatusLabel();
            SaveSettings();
        }

        private void BtnChooseSound_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "音效檔案 (*.wav;*.mp3;*.wma;*.m4a)|*.wav;*.mp3;*.wma;*.m4a|所有檔案 (*.*)|*.*";
                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    customSoundPath = ofd.FileName;
                    lblSoundName.Text = "目前音效：" + Path.GetFileName(customSoundPath);
                    lblSoundPath.Text = customSoundPath;
                    SaveSettings();
                }
            }
        }

        private void BtnDefaultSound_Click(object sender, EventArgs e)
        {
            customSoundPath = "";
            lblSoundName.Text = "目前音效：預設鈴聲";
            lblSoundPath.Text = "使用內建合成雙音鈴聲";
            SaveSettings();
        }

        private void BtnTestSound_Click(object sender, EventArgs e)
        {
            PlaySound();
        }

        private void TbVolume_Scroll(object sender, EventArgs e)
        {
            volume = tbVolume.Value;
            lblVolumeVal.Text = volume + "%";
            SaveSettings();
        }

        private void ChkAutoStart_CheckedChanged(object sender, EventArgs e)
        {
            SetAutoStartRegistry(chkAutoStart.Checked);
        }

        private void ChkMinimizeToTray_CheckedChanged(object sender, EventArgs e)
        {
            minimizeToTray = chkMinimizeToTray.Checked;
            SaveSettings();
        }

        // Registry & Settings Persistence
        private bool CheckAutoStartRegistry()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue("TimeChime");
                        if (val != null) return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private void SetAutoStartRegistry(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key != null)
                    {
                        if (enable)
                        {
                            string exePath = Application.ExecutablePath;
                            key.SetValue("TimeChime", "\"" + exePath + "\" --tray");
                        }
                        else
                        {
                            key.DeleteValue("TimeChime", false);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("設定開機自動啟動失敗: " + ex.Message, "錯誤", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SaveSettings()
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("Enabled=" + isEnabled);
                lines.Add("HalfHourMode=" + halfHourMode);
                lines.Add("AllDay=" + allDay);
                lines.Add("TimeStart=" + timeStart.ToString("HH:mm"));
                lines.Add("TimeEnd=" + timeEnd.ToString("HH:mm"));
                lines.Add("CustomSoundPath=" + (customSoundPath ?? ""));
                lines.Add("Volume=" + volume);
                lines.Add("MinimizeToTray=" + minimizeToTray);
                File.WriteAllLines(settingsPath, lines.ToArray());
            }
            catch { }
        }

        private void LoadSettings()
        {
            try
            {
                if (!File.Exists(settingsPath)) return;
                string[] lines = File.ReadAllLines(settingsPath);
                foreach (string line in lines)
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string key = line.Substring(0, idx).Trim();
                    string val = line.Substring(idx + 1).Trim();

                    if (key == "Enabled") bool.TryParse(val, out isEnabled);
                    else if (key == "HalfHourMode") bool.TryParse(val, out halfHourMode);
                    else if (key == "AllDay") bool.TryParse(val, out allDay);
                    else if (key == "TimeStart")
                    {
                        DateTime dt;
                        if (DateTime.TryParseExact(val, "HH:mm", null, System.Globalization.DateTimeStyles.None, out dt))
                            timeStart = new DateTime(2000, 1, 1, dt.Hour, dt.Minute, 0);
                    }
                    else if (key == "TimeEnd")
                    {
                        DateTime dt;
                        if (DateTime.TryParseExact(val, "HH:mm", null, System.Globalization.DateTimeStyles.None, out dt))
                            timeEnd = new DateTime(2000, 1, 1, dt.Hour, dt.Minute, 0);
                    }
                    else if (key == "CustomSoundPath") customSoundPath = val;
                    else if (key == "Volume")
                    {
                        int v;
                        if (int.TryParse(val, out v)) volume = Math.Max(0, Math.Min(100, v));
                    }
                    else if (key == "MinimizeToTray") bool.TryParse(val, out minimizeToTray);
                }
            }
            catch { }
        }
    }
}
