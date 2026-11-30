using System;
using System.IO;

namespace TimeLoggerApp
{
    /// <summary>
    /// Emplacement des données modifiables de l'application.
    /// Tout est sous le profil de l'utilisateur courant : aucun droit administrateur n'est nécessaire.
    /// </summary>
    internal static class AppPaths
    {
        // ApplicationData = %APPDATA% (roaming). Remplacer par LocalApplicationData
        // si tu préfères que les données restent propres à chaque machine.
        public static readonly string DataDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TimeLogger");

        public static string ConfigFilePath => Path.Combine(DataDirectory, "Config.xml");

        public static string DatabasePath => Path.Combine(DataDirectory, "database.db");

        static AppPaths()
        {
            Directory.CreateDirectory(DataDirectory);
        }
    }
}
