using System;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace GamerTimer
{

    public class ConfigForm : Form
    {
        private TextBox txtGameName;
        private NumericUpDown numHours;
        private NumericUpDown numMinutes;
        private Button btnColor;
        private Button btnStart;
        private Color selectedColor = Color.Red;

        public ConfigForm()
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Text = "Timer Setup";
            Size = new Size(300, 280);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;

            Label lblGame = new Label { Text = "Game:", Location = new Point(10, 15), AutoSize = true };
            txtGameName = new TextBox { Location = new Point(80, 12), Width = 150 };

            Label lblTime = new Label { Text = "Time (H/M):", Location = new Point(10, 50), AutoSize = true };
            numHours = new NumericUpDown { Location = new Point(80, 48), Width = 50, Maximum = 99 };
            numMinutes = new NumericUpDown { Location = new Point(140, 48), Width = 50, Maximum = 59 };

            btnColor = new Button { Text = "Color", Location = new Point(80, 85), Width = 150 };
            btnColor.Click += (s, e) => {
                using (ColorDialog cd = new ColorDialog())
                {
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        selectedColor = cd.Color;
                        btnColor.BackColor = selectedColor;
                    }
                }
            };

            Label lblHotkeys = new Label
            {
                Text = "Hotkeys:\nF2 - Start/Pause\nF3 - Save & Exit\nF4 - Settings",
                Location = new Point(80, 120),
                AutoSize = true,
                ForeColor = Color.Gray
            };

            btnStart = new Button { Text = "START", Location = new Point(80, 190), Width = 150, Height = 30 };
            btnStart.Click += BtnStart_Click;

            Controls.Add(lblGame);
            Controls.Add(txtGameName);
            Controls.Add(lblTime);
            Controls.Add(numHours);
            Controls.Add(numMinutes);
            Controls.Add(btnColor);
            Controls.Add(lblHotkeys);
            Controls.Add(btnStart);
        }

        private void BtnStart_Click(object sender, EventArgs e)
        {
            TimeSpan ts = new TimeSpan((int)numHours.Value, (int)numMinutes.Value, 0);
            TimerForm tf = new TimerForm(txtGameName.Text, ts, selectedColor);
            this.Hide();
            tf.ShowDialog();
            this.Close();
        }
    }

    public class MenuForm : Form
    {

        public Color SelectedColor { get; private set; }

        public MenuForm(Color currentColor)
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            SelectedColor = currentColor;
            Text = "Settings & Hotkeys";
            Size = new Size(250, 250);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            TopMost = true;

            Label lblHotkeys = new Label();
            lblHotkeys.Text = "Hotkeys:\n\nF2 - Start / Pause\nF3 - Save & Exit\nF4 - Open Menu";
            lblHotkeys.Location = new Point(20, 20);
            lblHotkeys.AutoSize = true;
            lblHotkeys.Font = new Font("Arial", 12, FontStyle.Bold);

            Button btnColor = new Button { Text = "Change Color", Location = new Point(20, 120), Width = 190, Height = 30 };
            btnColor.BackColor = currentColor;
            btnColor.Click += (s, e) => {
                using (ColorDialog cd = new ColorDialog())
                {
                    cd.Color = SelectedColor;
                    if (cd.ShowDialog() == DialogResult.OK)
                    {
                        SelectedColor = cd.Color;
                        btnColor.BackColor = SelectedColor;
                    }
                }
            };

            Button btnClose = new Button { Text = "Close & Resume", Location = new Point(20, 160), Width = 190, Height = 30 };
            btnClose.Click += (s, e) => {
                this.DialogResult = DialogResult.OK;
                this.Close();
            };

            Controls.Add(lblHotkeys);
            Controls.Add(btnColor);
            Controls.Add(btnClose);
        }
    }

    public class TimerForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private System.Windows.Forms.Timer timer;
        private TimeSpan timeRemaining;
        private bool isRunning = false;
        private Label timeLabel;
        private Label statusLabel;
        private string gameName;
        public Color timerColor;
        private readonly string saveFileName = "timer_secure.dat";
        private readonly byte[] key = Encoding.UTF8.GetBytes("GamerTimerSecretKey1234567890123");
        private readonly byte[] iv = Encoding.UTF8.GetBytes("1234567890123456");

        public TimerForm(string game, TimeSpan startTs, Color color)
        {
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            gameName = game;
            timerColor = color;
            timeRemaining = startTs;

            TopMost = true;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.Black;
            TransparencyKey = Color.Black;
            Size = new Size(800, 100);
            StartPosition = FormStartPosition.Manual;
            Location = new Point(Screen.PrimaryScreen.WorkingArea.Width - this.Width - 20, 20);

            timeLabel = new Label();
            timeLabel.ForeColor = timerColor;
            timeLabel.Font = new Font("Arial", 28, FontStyle.Bold);
            timeLabel.Size = new Size(800, 50);
            timeLabel.Location = new Point(0, 0);
            timeLabel.TextAlign = ContentAlignment.MiddleRight;
            Controls.Add(timeLabel);

            statusLabel = new Label();
            statusLabel.ForeColor = timerColor;
            statusLabel.Font = new Font("Arial", 14, FontStyle.Bold);
            statusLabel.Size = new Size(800, 30);
            statusLabel.Location = new Point(0, 50);
            statusLabel.Text = "Press F2 to resume/start";
            statusLabel.TextAlign = ContentAlignment.TopRight;
            statusLabel.Visible = !isRunning;
            Controls.Add(statusLabel);

            LoadData();
            UpdateLabel();

            timer = new System.Windows.Forms.Timer();
            timer.Interval = 1000;
            timer.Tick += Timer_Tick;

            RegisterHotKey(Handle, 1, 0, (uint)Keys.F2);
            RegisterHotKey(Handle, 2, 0, (uint)Keys.F3);
            RegisterHotKey(Handle, 3, 0, (uint)Keys.F4);
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (timeRemaining.TotalSeconds > 0)
            {
                timeRemaining = timeRemaining.Subtract(TimeSpan.FromSeconds(1));
                UpdateLabel();

                if (timeRemaining.TotalSeconds <= 0)
                {
                    timer.Stop();
                    if (File.Exists(saveFileName)) File.Delete(saveFileName);
                    Application.Restart();
                    Environment.Exit(0);
                }
            }
        }

        private void OpenMenu()
        {
            timer.Stop();
            isRunning = false;
            statusLabel.Visible = true;

            using (MenuForm menu = new MenuForm(timerColor))
            {
                menu.ShowDialog();
                timerColor = menu.SelectedColor;
                timeLabel.ForeColor = timerColor;
                statusLabel.ForeColor = timerColor;
            }

            if (timeRemaining.TotalSeconds > 0)
            {
                timer.Start();
                isRunning = true;
                statusLabel.Visible = false;
            }
        }

        private void UpdateLabel()
        {
            timeLabel.Text = string.IsNullOrEmpty(gameName) ? timeRemaining.ToString(@"hh\:mm\:ss") : $"{gameName} - {timeRemaining:hh\\:mm\\:ss}";
        }

        private void SaveData()
        {
            timer.Stop();
            string data = $"{gameName}|{timeRemaining.Ticks}|{timerColor.ToArgb()}";
            File.WriteAllBytes(saveFileName, Encrypt(data));
            Application.Exit();
        }

        private void LoadData()
        {
            if (File.Exists(saveFileName))
            {
                try
                {
                    string data = Decrypt(File.ReadAllBytes(saveFileName));
                    string[] parts = data.Split('|');
                    if (parts.Length == 3)
                    {
                        gameName = parts[0];
                        timeRemaining = new TimeSpan(long.Parse(parts[1]));
                        timerColor = Color.FromArgb(int.Parse(parts[2]));
                        timeLabel.ForeColor = timerColor;
                        statusLabel.ForeColor = timerColor;
                    }
                }
                catch
                {
                    File.Delete(saveFileName);
                }
            }
        }

        private byte[] Encrypt(string plainText)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key; aes.IV = iv;
                using (MemoryStream ms = new MemoryStream())
                {
                    using (CryptoStream cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
                    using (StreamWriter sw = new StreamWriter(cs)) sw.Write(plainText);
                    return ms.ToArray();
                }
            }
        }

        private string Decrypt(byte[] cipherText)
        {
            using (Aes aes = Aes.Create())
            {
                aes.Key = key; aes.IV = iv;
                using (MemoryStream ms = new MemoryStream(cipherText))
                using (CryptoStream cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Read))
                using (StreamReader sr = new StreamReader(cs)) return sr.ReadToEnd();
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == 1)
                {
                    isRunning = !isRunning;
                    if (isRunning) timer.Start();
                    else timer.Stop();
                    statusLabel.Visible = !isRunning;
                }
                else if (id == 2) SaveData();
                else if (id == 3) OpenMenu();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            UnregisterHotKey(Handle, 1);
            UnregisterHotKey(Handle, 2);
            UnregisterHotKey(Handle, 3);
            base.OnFormClosed(e);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (File.Exists("timer_secure.dat")) Application.Run(new TimerForm("", TimeSpan.Zero, Color.White));
            else Application.Run(new ConfigForm());
        }
    }
}