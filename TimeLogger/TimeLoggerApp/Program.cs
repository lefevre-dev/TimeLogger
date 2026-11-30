using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using TimeLoggerApp.Properties;

namespace TimeLoggerApp
{
    internal static class Program
    {
        /// <summary>
        /// Point d'entrée principal de l'application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Process curr = Process.GetCurrentProcess();
            Process[] procs = Process.GetProcessesByName(curr.ProcessName);

            if (procs.Count() > 1)
            {
                Application.Exit();
                return;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MyCustomApplicationContext());
        }
    }

    public class MyCustomApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon trayIcon;
        private readonly MenuItem autoStartItem;
        private readonly Timer timer = new Timer();
        private readonly Timer timer_icon = new Timer();
        private readonly Timer timer_day_report = new Timer();

        private DateTime last_time = new DateTime();
        private DateTime last_day_report_prompt_date = DateTime.MinValue;
        private Form1 form;
        private Summary summary;

        public MyCustomApplicationContext()
        {
            System.Reflection.Assembly assembly = System.Reflection.Assembly.GetExecutingAssembly();
            FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(assembly.Location);

            autoStartItem = new MenuItem("Start with Windows", ToggleAutoStart);

            trayIcon = new NotifyIcon
            {
                Icon = Resources.icon,
                Text = "v" + fvi.FileVersion,
                ContextMenu = new ContextMenu(new[]
                {
                    new MenuItem("Log", Log),
                    new MenuItem("Summary", Summary),
                    new MenuItem("Day report", DayReport),
                    new MenuItem("-"),
                    autoStartItem,
                    new MenuItem("Exit", Exit)
                }),
                Visible = true
            };

            ApplyAutoStartPreference();
            UpdateAutoStartMenu();

            int min = ConfigFile.Instance.GetValue<int>("Time", 20);
            long intervalMs = Math.Max(1, min) * 60L * 1000;
            timer.Interval = (int)Math.Min(intervalMs, int.MaxValue);
            timer.Tick += OnTimerLog;
            timer.Start();

            timer_icon.Interval = 1000;
            timer_icon.Tick += OnTimerIcon;
            timer_icon.Start();

            timer_day_report.Interval = 60 * 1000;
            timer_day_report.Tick += OnTimerDayReport;
            timer_day_report.Start();

            CheckDayReportSchedule();
            UpdateTrayIcon();
        }

        private void UpdateAutoStartMenu()
        {
            bool enabled = AutoStart.IsEnabled;
            autoStartItem.Checked = enabled;
            autoStartItem.Text = enabled
                ? "Start with Windows (on)"
                : "Start with Windows (off)";
        }

        /// <summary>
        /// Active le démarrage automatique au premier lancement, puis respecte
        /// le choix de l'utilisateur enregistré dans Config.xml.
        /// </summary>
        private void ApplyAutoStartPreference()
        {
            bool wanted = ConfigFile.Instance.GetValue<bool>("StartWithWindows", true);

            if (!ConfigFile.Instance.HasValue("StartWithWindows"))
            {
                ConfigFile.Instance.SetValue("StartWithWindows", true);
            }

            try
            {
                if (wanted)
                {
                    // Réécrit aussi la commande si une mise à jour ClickOnce a changé le chemin.
                    AutoStart.Enable();
                }
                else if (AutoStart.IsEnabled)
                {
                    AutoStart.Disable();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Démarrage automatique non appliqué : " + ex.Message);
            }
        }

        private void ToggleAutoStart(object sender, EventArgs e)
        {
            try
            {
                bool enabled = AutoStart.Toggle();
                ConfigFile.Instance.SetValue("StartWithWindows", enabled);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Impossible de modifier le démarrage automatique : " + ex.Message,
                    "TimeLogger",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            UpdateAutoStartMenu();
        }

        private void UpdateTrayIcon()
        {
            // Réservé à une future progression visuelle du timer.
        }

        private void OnTimerIcon(object sender, EventArgs e)
        {
            UpdateTrayIcon();
        }

        private void OnTimerDayReport(object sender, EventArgs e)
        {
            CheckDayReportSchedule();
        }

        private void CheckDayReportSchedule()
        {
            DateTime now = DateTime.Now;
            int dayReportHour = ConfigFile.Instance.GetValue<int>("DayReportHour", 17);

            if (last_day_report_prompt_date.Date == now.Date)
            {
                return;
            }

            if (now.Hour >= dayReportHour)
            {
                last_day_report_prompt_date = now.Date;
                DayReport(this, EventArgs.Empty);
            }
        }

        private void Log(object sender, EventArgs e)
        {
            last_time = DateTime.Now;
            OnTimerLog(sender, e);
        }

        private void DayReport(object sender, EventArgs e)
        {
            string report = ShowDayReportPopup();
            if (string.IsNullOrWhiteSpace(report))
            {
                return;
            }

            DateTime now = DateTime.Now;
            SqliteUtil.InsertReport(
                now.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern + " " +
                             CultureInfo.CurrentCulture.DateTimeFormat.LongTimePattern),
                report.Trim());

            last_day_report_prompt_date = now.Date;
        }

        private string ShowDayReportPopup()
        {
            using (Form popup = new Form())
            {
                popup.Width = 600;
                popup.Height = 270;
                popup.FormBorderStyle = FormBorderStyle.FixedDialog;
                popup.Text = "Day report";
                popup.StartPosition = FormStartPosition.CenterScreen;
                popup.TopMost = true;

                var label = new Label
                {
                    Left = 12,
                    Top = 12,
                    Width = 560,
                    Text = "Saisir le rapport de la journée"
                };
                var textBox = new TextBox
                {
                    Left = 12,
                    Top = 35,
                    Width = 560,
                    Height = 150,
                    Multiline = true
                };
                var buttonOk = new Button
                {
                    Text = "Ajouter",
                    Left = 497,
                    Width = 75,
                    Top = 195,
                    DialogResult = DialogResult.OK
                };
                var buttonCancel = new Button
                {
                    Text = "Annuler",
                    Left = 412,
                    Width = 75,
                    Top = 195,
                    DialogResult = DialogResult.Cancel
                };

                popup.Controls.Add(label);
                popup.Controls.Add(textBox);
                popup.Controls.Add(buttonOk);
                popup.Controls.Add(buttonCancel);
                popup.AcceptButton = buttonOk;
                popup.CancelButton = buttonCancel;

                return popup.ShowDialog() == DialogResult.OK ? textBox.Text : string.Empty;
            }
        }

        /// <summary>
        /// Affichage de la fenêtre de log des temps.
        /// </summary>
        private void OnTimerLog(object sender, EventArgs e)
        {
            if (form == null || form.isclosed)
            {
                form = new Form1();
                form.Show();
                form.TopMost = true;
                form.isclosed = false;
            }
            else
            {
                DateTime now = DateTime.Now;
                SqliteUtil.InsertData(
                    now.ToString(CultureInfo.CurrentCulture.DateTimeFormat.ShortDatePattern + " " +
                                 CultureInfo.CurrentCulture.DateTimeFormat.LongTimePattern),
                    "AFK");
            }
        }

        /// <summary>
        /// Quitter l'application.
        /// </summary>
        private void Exit(object sender, EventArgs e)
        {
            trayIcon.Visible = false;
            timer.Stop();
            timer_icon.Stop();
            timer_day_report.Stop();
            Application.Exit();
        }

        /// <summary>
        /// Affichage du résumé des temps.
        /// </summary>
        private void Summary(object sender, EventArgs e)
        {
            if (summary == null || summary.isclosed)
            {
                summary = new Summary();
                summary.Show();
                summary.isclosed = false;
            }
        }
    }
}
