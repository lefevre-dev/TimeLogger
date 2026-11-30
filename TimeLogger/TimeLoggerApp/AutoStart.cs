using Microsoft.Win32;
using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace TimeLoggerApp
{
    /// <summary>
    /// Lance TimeLogger à la connexion de l'utilisateur courant.
    /// Écrit uniquement dans HKCU : aucun droit administrateur n'est nécessaire.
    /// </summary>
    internal static class AutoStart
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "TimeLogger";

        public static bool IsEnabled
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return key != null && key.GetValue(ValueName) as string != null;
                }
            }
        }

        public static void Enable()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Impossible d'ouvrir la clé de démarrage automatique.");
                }

                key.SetValue(ValueName, GetLaunchCommand());
            }
        }

        public static void Disable()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (key != null)
                {
                    key.DeleteValue(ValueName, false);
                }
            }
        }

        /// <summary>
        /// Réécrit la commande au démarrage si l'option est active.
        /// Utile après une mise à jour ClickOnce.
        /// </summary>
        public static void Refresh()
        {
            if (IsEnabled)
            {
                Enable();
            }
        }

        public static bool Toggle()
        {
            if (IsEnabled)
            {
                Disable();
            }
            else
            {
                Enable();
            }

            return IsEnabled;
        }

        /// <summary>
        /// Préfère le raccourci ClickOnce .appref-ms, qui pointe toujours vers
        /// la version courante, au lieu du chemin versionné de l'exe.
        /// </summary>
        private static string GetLaunchCommand()
        {
            string target = FindClickOnceShortcut() ?? Application.ExecutablePath;
            return $"\"{target}\"";
        }

        private static string FindClickOnceShortcut()
        {
            try
            {
                string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
                if (string.IsNullOrWhiteSpace(programs))
                {
                    return null;
                }

                return Directory.GetFiles(programs, "*TimeLogger*.appref-ms", SearchOption.AllDirectories)
                                .FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }
    }
}
