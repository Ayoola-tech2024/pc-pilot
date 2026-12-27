using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

namespace PcPilotSetup
{
    class SetupForm : Form
    {
        private TextBox _keyBox;
        private ComboBox _browserBox;
        private ComboBox _voiceBox;
        private CheckBox _shortcutChk;
        private Label _statusLbl;
        private Button _launchBtn;
        private readonly string _appDir;
        private readonly string _envFile;

        public SetupForm()
        {
            _appDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            _envFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".config\pc-pilot\env");

            Text = "PC Pilot — Setup & Launch";
            Size = new Size(490, 440);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            BackColor = Color.FromArgb(15, 23, 42);
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Segoe UI", 9.5f);

            var title = new Label
            {
                Text = "PC Pilot Live Voice",
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                ForeColor = Color.FromArgb(56, 189, 248),
                Location = new Point(28, 22),
                AutoSize = true
            };
            Controls.Add(title);

            var sub = new Label
            {
                Text = "Windows live voice + vision desktop assistant (Gemini 4 Live)",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(30, 58),
                AutoSize = true
            };
            Controls.Add(sub);

            var keyLbl = new Label
            {
                Text = "Gemini API Key:",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Location = new Point(30, 100),
                AutoSize = true
            };
            Controls.Add(keyLbl);

            var getKeyLink = new LinkLabel
            {
                Text = "Get a free key →",
                LinkColor = Color.FromArgb(34, 211, 238),
                ActiveLinkColor = Color.White,
                Location = new Point(332, 100),
                AutoSize = true
            };
            getKeyLink.LinkClicked += (s, e) =>
            {
                try { Process.Start(new ProcessStartInfo("https://aistudio.google.com/apikey") { UseShellExecute = true }); }
                catch { }
            };
            Controls.Add(getKeyLink);

            _keyBox = new TextBox
            {
                Location = new Point(30, 125),
                Width = 415,
                UseSystemPasswordChar = true,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 10.5f)
            };
            Controls.Add(_keyBox);

            var showKey = new CheckBox
            {
                Text = "Show key",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(30, 155),
                AutoSize = true
            };
            showKey.CheckedChanged += (s, e) => _keyBox.UseSystemPasswordChar = !showKey.Checked;
            Controls.Add(showKey);

            var browserLbl = new Label
            {
                Text = "Preferred browser for links:",
                Location = new Point(30, 190),
                AutoSize = true
            };
            Controls.Add(browserLbl);

            _browserBox = new ComboBox
            {
                Location = new Point(30, 214),
                Width = 195,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White
            };
            _browserBox.Items.AddRange(new object[] { "default", "chrome", "edge", "brave", "firefox", "ego" });
            _browserBox.SelectedIndex = 0;
            Controls.Add(_browserBox);

            var voiceLbl = new Label
            {
                Text = "Voice:",
                Location = new Point(250, 190),
                AutoSize = true
            };
            Controls.Add(voiceLbl);

            _voiceBox = new ComboBox
            {
                Location = new Point(250, 214),
                Width = 195,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(30, 41, 59),
                ForeColor = Color.White
            };
            _voiceBox.Items.AddRange(new object[] { "Aoede", "Puck", "Charon", "Kore", "Fenrir" });
            _voiceBox.SelectedIndex = 0;
            Controls.Add(_voiceBox);

            _shortcutChk = new CheckBox
            {
                Text = "Create Desktop shortcut (PC Pilot Live Voice)",
                Checked = true,
                ForeColor = Color.FromArgb(203, 213, 225),
                Location = new Point(30, 258),
                AutoSize = true
            };
            Controls.Add(_shortcutChk);

            _statusLbl = new Label
            {
                Text = "Key is saved locally with user-only permissions (never uploaded anywhere).",
                ForeColor = Color.FromArgb(148, 163, 184),
                Location = new Point(30, 290),
                Size = new Size(415, 34)
            };
            Controls.Add(_statusLbl);

            _launchBtn = new Button
            {
                Text = "Save && Launch PC Pilot",
                Location = new Point(30, 336),
                Size = new Size(415, 44),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(14, 165, 233),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            _launchBtn.FlatAppearance.BorderSize = 0;
            _launchBtn.Click += OnSaveAndLaunch;
            Controls.Add(_launchBtn);

            LoadExisting();
            AcceptButton = _launchBtn;
        }

        private void LoadExisting()
        {
            if (!File.Exists(_envFile)) return;
            try
            {
                foreach (var line in File.ReadAllLines(_envFile))
                {
                    var t = line.Trim();
                    if (t.StartsWith("GEMINI_API_KEY="))
                        _keyBox.Text = t.Substring("GEMINI_API_KEY=".Length).Trim().Trim('"', '\'');
                    else if (t.StartsWith("PC_PILOT_BROWSER="))
                    {
                        var v = t.Substring("PC_PILOT_BROWSER=".Length).Trim().ToLowerInvariant();
                        int idx = _browserBox.Items.IndexOf(v);
                        if (idx >= 0) _browserBox.SelectedIndex = idx;
                    }
                    else if (t.StartsWith("PC_PILOT_VOICE="))
                    {
                        var v = t.Substring("PC_PILOT_VOICE=".Length).Trim();
                        int idx = _voiceBox.Items.IndexOf(v);
                        if (idx >= 0) _voiceBox.SelectedIndex = idx;
                    }
                }
                if (!string.IsNullOrEmpty(_keyBox.Text))
                    SetStatus("Existing key loaded — click Launch or update your settings.", Color.FromArgb(52, 211, 153));
            }
            catch { }
        }

        private void SetStatus(string msg, Color color)
        {
            _statusLbl.Text = msg;
            _statusLbl.ForeColor = color;
            _statusLbl.Refresh();
        }

        private static bool IsNodeInstalled()
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo
                {
                    FileName = "node",
                    Arguments = "-v",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });
                if (p == null) return false;
                string v = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(3000);
                return p.ExitCode == 0 && v.StartsWith("v");
            }
            catch { return false; }
        }

        private void SavePrivateEnv(string key, string browser, string voice)
        {
            string dir = Path.GetDirectoryName(_envFile);
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var sb = new StringBuilder();
            sb.AppendLine("GEMINI_API_KEY=" + key);
            sb.AppendLine("PC_PILOT_BROWSER=" + browser);
            sb.AppendLine("PC_PILOT_VOICE=" + voice);
            File.WriteAllText(_envFile, sb.ToString(), new UTF8Encoding(false));

            try
            {
                var sec = File.GetAccessControl(_envFile);
                sec.SetAccessRuleProtection(true, false);
                var rules = sec.GetAccessRules(true, true, typeof(SecurityIdentifier));
                foreach (FileSystemAccessRule r in rules) sec.RemoveAccessRule(r);
                var me = WindowsIdentity.GetCurrent().User;
                sec.AddAccessRule(new FileSystemAccessRule(me, FileSystemRights.FullControl, AccessControlType.Allow));
                File.SetAccessControl(_envFile, sec);
            }
            catch { }
        }

        private void CreateDesktopShortcut(string startPs1)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string lnk = Path.Combine(desktop, "PC Pilot Live Voice.lnk");
            string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            dynamic shell = Activator.CreateInstance(shellType);
            dynamic sc = shell.CreateShortcut(lnk);
            sc.TargetPath = ps;
            sc.Arguments = "-ExecutionPolicy Bypass -File \"" + startPs1 + "\"";
            sc.WorkingDirectory = _appDir;
            sc.IconLocation = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "shell32.dll") + ",220";
            sc.Description = "Launch PC Pilot Live Voice (Gemini 4 Live + UIA + Zoom Precision)";
            sc.Save();
        }

        private void OnSaveAndLaunch(object sender, EventArgs e)
        {
            string key = _keyBox.Text.Trim();
            if (string.IsNullOrEmpty(key))
            {
                SetStatus("Please paste your Gemini API key first.", Color.FromArgb(248, 113, 113));
                _keyBox.Focus();
                return;
            }

            if (!IsNodeInstalled())
            {
                var ans = MessageBox.Show(
                    "Node.js 22+ is required to run PC Pilot, and it isn't installed yet.\n\nClick OK to open the official Node.js download page.",
                    "Node.js Required",
                    MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Information
                );
                if (ans == DialogResult.OK)
                {
                    try { Process.Start(new ProcessStartInfo("https://nodejs.org/") { UseShellExecute = true }); }
                    catch { }
                }
                return;
            }

            string startPs1 = Path.Combine(_appDir, "start.ps1");
            if (!File.Exists(startPs1))
            {
                MessageBox.Show(
                    "Could not find start.ps1 next to PC-Pilot-Setup.exe.\n\nMake sure you extracted the whole PC-Pilot zip folder before running setup.",
                    "Extract Zip First",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            try
            {
                SetStatus("Saving key privately...", Color.FromArgb(56, 189, 248));
                SavePrivateEnv(key, _browserBox.SelectedItem.ToString(), _voiceBox.SelectedItem.ToString());

                if (_shortcutChk.Checked)
                {
                    SetStatus("Creating Desktop shortcut...", Color.FromArgb(56, 189, 248));
                    CreateDesktopShortcut(startPs1);
                }

                SetStatus("Launching PC Pilot Live Voice...", Color.FromArgb(52, 211, 153));
                string ps = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe");
                Process.Start(new ProcessStartInfo
                {
                    FileName = ps,
                    Arguments = "-ExecutionPolicy Bypass -File \"" + startPs1 + "\"",
                    WorkingDirectory = _appDir,
                    UseShellExecute = true
                });
                Close();
            }
            catch (Exception ex)
            {
                SetStatus("Error: " + ex.Message, Color.FromArgb(248, 113, 113));
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }
}
