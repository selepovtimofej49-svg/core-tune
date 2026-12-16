using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CoreTuneSetup
{
    public class OrangeProgressBar : Control
    {
        private float _displayValue = 0f;
        private int _targetValue = 0;
        private Timer animTimer;

        public int Value
        {
            get { return _targetValue; }
            set
            {
                _targetValue = Math.Max(0, Math.Min(100, value));
                if (animTimer != null && !animTimer.Enabled) animTimer.Start();
                Invalidate();
            }
        }

        public OrangeProgressBar()
        {
            Size = new Size(516, 16);
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += delegate
            {
                float diff = _targetValue - _displayValue;
                if (Math.Abs(diff) < 0.4f)
                {
                    _displayValue = _targetValue;
                    animTimer.Stop();
                }
                else
                {
                    _displayValue += diff * 0.25f;
                }
                Invalidate();
            };
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
                animTimer = null;
            }
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Parent != null ? Parent.BackColor : Color.FromArgb(14, 14, 17));

            Rectangle track = new Rectangle(0, 0, Width - 1, Height - 1);
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(34, 34, 40)))
            using (Pen border = new Pen(Color.FromArgb(56, 56, 66), 1f))
            {
                g.FillRectangle(bg, track);
                g.DrawRectangle(border, track);
            }

            int fillW = (int)((Width - 2) * (_displayValue / 100.0));
            if (fillW > 0)
            {
                Rectangle fill = new Rectangle(1, 1, fillW, Height - 2);
                using (LinearGradientBrush grad = new LinearGradientBrush(
                    new Point(0, 0), new Point(Math.Max(1, Width), 0),
                    Color.FromArgb(230, 88, 0), Color.FromArgb(255, 148, 42)))
                {
                    g.FillRectangle(grad, fill);
                }
            }
        }
    }

    public class SetupForm : Form
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;

        private const string UninstallRegKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\CoreTune";

        private string lang = "RU";
        private bool uninstallMode = false;
        private Label lblSub;
        private Label lblLangTitle;
        private Label lblPathTitle;
        private Label lblStatus;
        private TextBox txtPath;
        private Button btnBrowse;
        private Button btnLangRu, btnLangEn, btnLangUk;
        private Button btnInstall;
        private OrangeProgressBar pb;

        public SetupForm(bool isUninstall)
        {
            uninstallMode = isUninstall;
            LoadSavedLangOrUninstallDir();

            Text = uninstallMode ? "CORE//TUNE Uninstall" : "CORE//TUNE Setup v0.13";
            Size = new Size(564, 348);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ShowInTaskbar = true;
            BackColor = Color.FromArgb(14, 14, 17);
            ForeColor = Color.FromArgb(242, 242, 246);
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);

            try
            {
                int useDark = 1;
                DwmSetWindowAttribute(this.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref useDark, sizeof(int));
                DwmSetWindowAttribute(this.Handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref useDark, sizeof(int));
                string ico = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CoreTune.ico");
                if (File.Exists(ico)) this.Icon = new Icon(ico);
            }
            catch { }

            Label lblTitle = new Label
            {
                Text = uninstallMode ? "CORE // TUNE — UNINSTALL" : "CORE // TUNE — SETUP",
                ForeColor = Color.FromArgb(255, 107, 0),
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                Location = new Point(22, 16),
                AutoSize = true
            };

            lblSub = new Label
            {
                ForeColor = Color.FromArgb(155, 155, 166),
                Location = new Point(22, 48),
                Size = new Size(516, 20)
            };

            lblLangTitle = new Label
            {
                ForeColor = Color.FromArgb(255, 122, 20),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(22, 76),
                AutoSize = true
            };

            btnLangRu = MakeLangBtn("RU", 22, 98);
            btnLangEn = MakeLangBtn("EN", 82, 98);
            btnLangUk = MakeLangBtn("UK", 142, 98);

            btnLangRu.Click += delegate { lang = "RU"; ApplySetupLang(); };
            btnLangEn.Click += delegate { lang = "EN"; ApplySetupLang(); };
            btnLangUk.Click += delegate { lang = "UK"; ApplySetupLang(); };

            lblPathTitle = new Label
            {
                ForeColor = Color.FromArgb(255, 122, 20),
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Location = new Point(22, 136),
                AutoSize = true
            };

            string defaultDir = GetInstalledDirOrDefault();
            txtPath = new TextBox
            {
                Text = defaultDir,
                Location = new Point(22, 158),
                Size = new Size(416, 26),
                BackColor = Color.FromArgb(24, 24, 30),
                ForeColor = Color.FromArgb(242, 242, 246),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.2f)
            };

            btnBrowse = new Button
            {
                Location = new Point(446, 157),
                Size = new Size(92, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(26, 26, 32),
                ForeColor = Color.FromArgb(242, 242, 246),
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnBrowse.FlatAppearance.BorderColor = Color.FromArgb(65, 65, 78);
            btnBrowse.Click += BrowseFolder;

            lblStatus = new Label
            {
                Location = new Point(22, 198),
                Size = new Size(516, 20),
                ForeColor = Color.FromArgb(215, 215, 224)
            };

            pb = new OrangeProgressBar
            {
                Location = new Point(22, 222),
                Size = new Size(516, 16),
                Value = 0
            };

            btnInstall = new Button
            {
                Location = new Point(328, 254),
                Size = new Size(210, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(255, 107, 0),
                ForeColor = Color.FromArgb(14, 14, 17),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnInstall.FlatAppearance.BorderSize = 0;
            btnInstall.Click += delegate
            {
                if (uninstallMode) RunUninstall();
                else RunInstall();
            };

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSub, lblLangTitle,
                btnLangRu, btnLangEn, btnLangUk,
                lblPathTitle, txtPath, btnBrowse,
                lblStatus, pb, btnInstall
            });

            ApplySetupLang();
        }

        private void LoadSavedLangOrUninstallDir()
        {
            try
            {
                string cfgPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoreTune", "lang.cfg");
                if (File.Exists(cfgPath))
                {
                    string v = File.ReadAllText(cfgPath).Trim().ToUpperInvariant();
                    if (v == "RU" || v == "EN" || v == "UK") lang = v;
                }
            }
            catch { }
        }

        private string GetInstalledDirOrDefault()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallRegKey))
                {
                    if (k != null)
                    {
                        object loc = k.GetValue("InstallLocation");
                        if (loc != null && !string.IsNullOrWhiteSpace(loc.ToString()))
                            return loc.ToString();
                    }
                }
            }
            catch { }
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoreTune");
        }

        private Button MakeLangBtn(string text, int x, int y)
        {
            Button b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(52, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            return b;
        }

        private string T(string ru, string en, string uk)
        {
            if (lang == "EN") return en;
            if (lang == "UK") return uk;
            return ru;
        }

        private void StyleLangButtons()
        {
            Button[] arr = { btnLangRu, btnLangEn, btnLangUk };
            string[] codes = { "RU", "EN", "UK" };
            for (int i = 0; i < arr.Length; i++)
            {
                bool active = (lang == codes[i]);
                arr[i].BackColor = active ? Color.FromArgb(255, 107, 0) : Color.FromArgb(24, 24, 30);
                arr[i].ForeColor = active ? Color.FromArgb(14, 14, 17) : Color.FromArgb(230, 230, 236);
                arr[i].FlatAppearance.BorderColor = active ? Color.FromArgb(255, 107, 0) : Color.FromArgb(58, 58, 70);
            }
        }

        private void ApplySetupLang()
        {
            StyleLangButtons();
            if (uninstallMode)
            {
                lblSub.Text = T(
                    "Удаление CORE//TUNE, ярлыков и записи из Параметров Windows",
                    "Uninstall CORE//TUNE, shortcuts and Windows Settings entry",
                    "Видалення CORE//TUNE, ярликів та запису з Параметрів Windows"
                );
                lblPathTitle.Text = T("ПАПКА УСТАНОВКИ ДЛЯ УДАЛЕНИЯ", "INSTALL FOLDER TO REMOVE", "ПАПКА ВСТАНОВЛЕННЯ ДЛЯ ВИДАЛЕННЯ");
                if (pb.Value == 0)
                    lblStatus.Text = T("Готово к удалению.", "Ready to uninstall.", "Готово до видалення.");
                btnInstall.Text = T("Удалить CORE//TUNE", "Uninstall CORE//TUNE", "Видалити CORE//TUNE");
            }
            else
            {
                lblSub.Text = T(
                    "Установка утилиты, выбор папки, языка и регистрация удаления",
                    "Install utility, choose folder, language and register uninstall",
                    "Встановлення утиліти, вибір папки, мови та реєстрація видалення"
                );
                lblPathTitle.Text = T("ПАПКА УСТАНОВКИ (МОЖНО ИЗМЕНИТЬ)", "DESTINATION FOLDER (EDITABLE)", "ПАПКА ВСТАНОВЛЕННЯ (МОЖНА ЗМІНИТИ)");
                if (pb.Value == 0)
                    lblStatus.Text = T("Готово к установке.", "Ready to install.", "Готово до встановлення.");
                btnInstall.Text = T("Установить и запустить", "Install & Launch", "Встановити та запустити");
            }
            lblLangTitle.Text = T("ЯЗЫК УСТАНОВКИ И ПРОГРАММЫ", "INSTALLER & APP LANGUAGE", "МОВА ВСТАНОВЛЕННЯ ТА ПРОГРАМИ");
            btnBrowse.Text = T("Обзор...", "Browse...", "Огляд...");
        }

        private void BrowseFolder(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.SelectedPath = txtPath.Text;
                fbd.Description = T("Выберите папку для установки CORE//TUNE", "Choose destination folder for CORE//TUNE", "Оберіть папку для встановлення CORE//TUNE");
                if (fbd.ShowDialog() == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    txtPath.Text = fbd.SelectedPath;
                }
            }
        }

        private void CreateShortcut(string lnkPath, string targetExe, string workDir, string iconFile)
        {
            string psCmd = string.Format(
                "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut('{0}'); $s.TargetPath = '{1}'; $s.WorkingDirectory = '{2}'; $s.IconLocation = '{3},0'; $s.Save()",
                lnkPath.Replace("'", "''"),
                targetExe.Replace("'", "''"),
                workDir.Replace("'", "''"),
                iconFile.Replace("'", "''")
            );
            ProcessStartInfo psi = new ProcessStartInfo("powershell", "-NoProfile -Command \"" + psCmd + "\"")
            {
                CreateNoWindow = true,
                UseShellExecute = false
            };
            using (Process p = Process.Start(psi))
            {
                if (p != null) p.WaitForExit(6000);
            }
        }

        private void RegisterUninstallEntry(string dstDir, string exeDst, string uninstallerExeDst, string iconTarget)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallRegKey))
                {
                    if (k != null)
                    {
                        string uninstallCmd = string.Format("\"{0}\"", uninstallerExeDst);
                        k.SetValue("DisplayName", "CORE//TUNE", RegistryValueKind.String);
                        k.SetValue("DisplayVersion", "0.13.0", RegistryValueKind.String);
                        k.SetValue("Publisher", "CORE//TUNE Project", RegistryValueKind.String);
                        k.SetValue("InstallLocation", dstDir, RegistryValueKind.String);
                        k.SetValue("DisplayIcon", iconTarget + ",0", RegistryValueKind.String);
                        k.SetValue("UninstallString", uninstallCmd, RegistryValueKind.String);
                        k.SetValue("QuietUninstallString", uninstallCmd + " /silent", RegistryValueKind.String);
                        k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                        k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        k.SetValue("EstimatedSize", 256, RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        private void RunInstall()
        {
            string dstDir = txtPath.Text.Trim();
            if (string.IsNullOrEmpty(dstDir))
            {
                MessageBox.Show(T("Укажи путь установки.", "Please enter a destination folder.", "Вкажи шлях встановлення."), "CORE//TUNE Setup", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnInstall.Enabled = false;
            btnBrowse.Enabled = false;
            string srcDir = AppDomain.CurrentDomain.BaseDirectory;

            try
            {
                lblStatus.Text = T("Создание папки установки...", "Creating destination folder...", "Створення папки встановлення...");
                pb.Value = 20;
                Application.DoEvents();
                Directory.CreateDirectory(dstDir);

                string cfgDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoreTune");
                Directory.CreateDirectory(cfgDir);
                File.WriteAllText(Path.Combine(cfgDir, "lang.cfg"), lang, Encoding.ASCII);

                string exeSrc = Path.Combine(srcDir, "CoreTune.exe");
                string exeDst = Path.Combine(dstDir, "CoreTune.exe");
                if (File.Exists(exeSrc)) File.Copy(exeSrc, exeDst, true);

                string icoSrc = Path.Combine(srcDir, "CoreTune.ico");
                string icoDst = Path.Combine(dstDir, "CoreTune.ico");
                if (File.Exists(icoSrc)) File.Copy(icoSrc, icoDst, true);

                string uninstDst = Path.Combine(dstDir, "Uninstall_CoreTune.exe");
                try { File.Copy(Application.ExecutablePath, uninstDst, true); } catch { uninstDst = exeDst; }

                lblStatus.Text = T("Создание ярлыков и регистрация в системе...", "Creating shortcuts & registering uninstaller...", "Створення ярликів та реєстрація у системі...");
                pb.Value = 65;
                Application.DoEvents();

                string iconTarget = File.Exists(icoDst) ? icoDst : exeDst;
                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "CORE-TUNE.lnk");
                CreateShortcut(desktopLnk, exeDst, dstDir, iconTarget);

                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "CORE-TUNE");
                Directory.CreateDirectory(startMenuDir);
                CreateShortcut(Path.Combine(startMenuDir, "CORE-TUNE.lnk"), exeDst, dstDir, iconTarget);
                CreateShortcut(Path.Combine(startMenuDir, "Uninstall CORE-TUNE.lnk"), uninstDst, dstDir, iconTarget);

                RegisterUninstallEntry(dstDir, exeDst, uninstDst, iconTarget);

                pb.Value = 100;
                lblStatus.Text = T("Установка завершена! Запуск...", "Installation complete! Launching...", "Встановлення завершено! Запуск...");
                Application.DoEvents();

                if (File.Exists(exeDst))
                {
                    Process.Start(new ProcessStartInfo(exeDst) { UseShellExecute = true });
                }

                Close();
            }
            catch (Exception ex)
            {
                btnInstall.Enabled = true;
                btnBrowse.Enabled = true;
                MessageBox.Show("Error: " + ex.Message, "CORE//TUNE Setup", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RunUninstall()
        {
            btnInstall.Enabled = false;
            btnBrowse.Enabled = false;
            string dstDir = txtPath.Text.Trim();

            try
            {
                lblStatus.Text = T("Закрытие процессов CORE//TUNE...", "Closing CORE//TUNE processes...", "Закриття процесів CORE//TUNE...");
                pb.Value = 25;
                Application.DoEvents();

                foreach (Process p in Process.GetProcessesByName("CoreTune"))
                {
                    try { p.Kill(); p.WaitForExit(2000); } catch { }
                }

                lblStatus.Text = T("Удаление ярлыков и записи в реестре...", "Removing shortcuts & registry entry...", "Видалення ярликів та запису у реєстрі...");
                pb.Value = 60;
                Application.DoEvents();

                try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegKey, false); } catch { }

                string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "CORE-TUNE.lnk");
                try { if (File.Exists(desktopLnk)) File.Delete(desktopLnk); } catch { }

                string startMenuDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "CORE-TUNE");
                try { if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true); } catch { }

                lblStatus.Text = T("Удаление файлов программы...", "Removing program files...", "Видалення файлів програми...");
                pb.Value = 85;
                Application.DoEvents();

                if (!string.IsNullOrEmpty(dstDir) && Directory.Exists(dstDir))
                {
                    string cmdArgs = string.Format("/c ping 127.0.0.1 -n 2 > nul & rd /s /q \"{0}\"", dstDir);
                    Process.Start(new ProcessStartInfo("cmd.exe", cmdArgs)
                    {
                        CreateNoWindow = true,
                        UseShellExecute = false,
                        WindowStyle = ProcessWindowStyle.Hidden
                    });
                }

                pb.Value = 100;
                lblStatus.Text = T("CORE//TUNE удалён.", "CORE//TUNE uninstalled.", "CORE//TUNE видалено.");
                Application.DoEvents();
                MessageBox.Show(
                    T("CORE//TUNE удалён из системы.", "CORE//TUNE has been uninstalled.", "CORE//TUNE видалено із системи."),
                    "CORE//TUNE",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
                Close();
            }
            catch (Exception ex)
            {
                btnInstall.Enabled = true;
                btnBrowse.Enabled = true;
                MessageBox.Show("Error: " + ex.Message, "CORE//TUNE Uninstall", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        [STAThread]
        public static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool isUninst = false;
            if (args != null)
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = (args[i] ?? "").ToLowerInvariant();
                    if (a == "/uninstall" || a == "--uninstall" || a == "-uninstall")
                        isUninst = true;
                }
            }
            string selfName = Path.GetFileNameWithoutExtension(Application.ExecutablePath).ToLowerInvariant();
            if (selfName.StartsWith("uninstall")) isUninst = true;

            Application.Run(new SetupForm(isUninst));
        }
    }
}
