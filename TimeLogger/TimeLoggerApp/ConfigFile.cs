using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace TimeLoggerApp
{
    public class ConfigFile
    {
        #region Constantes

        private const string DefaultConfig =
            "<?xml version=\"1.0\" encoding=\"utf-8\" ?>\r\n" +
            "<Configuration>\r\n" +
            "  <!--Temps entre chaque rappel en minute -->\r\n" +
            "  <Time>20</Time>\r\n" +
            "  <!--Heure de déclenchement automatique du day report -->\r\n" +
            "  <DayReportHour>17</DayReportHour>\r\n" +
            "  <!--Lancer TimeLogger à la connexion de l'utilisateur -->\r\n" +
            "  <StartWithWindows>true</StartWithWindows>\r\n" +
            "</Configuration>\r\n";

        #endregion

        #region Propriétés

        /// <summary>
        /// Fichier de configuration dans le profil utilisateur, jamais dans le dossier d'installation.
        /// </summary>
        public static String ConfigFileName => AppPaths.ConfigFilePath;

        private readonly XDocument _xDoc;
        public XDocument XDoc => _xDoc;

        #endregion

        #region Singleton

        private static ConfigFile _instance;
        public static ConfigFile Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new ConfigFile();
                }
                return _instance;
            }
            set { _instance = value; }
        }

        #endregion

        #region Constructeur

        private ConfigFile()
        {
            EnsureConfigFile();

            try
            {
                _xDoc = XDocument.Load(ConfigFileName);
            }
            catch
            {
                RecreateConfigFile();
                _xDoc = XDocument.Load(ConfigFileName);
            }
        }

        #endregion

        #region Méthodes privées

        private static void EnsureConfigFile()
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);

            if (File.Exists(ConfigFileName))
            {
                return;
            }

            string template = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "Config.xml");
            if (File.Exists(template))
            {
                File.Copy(template, ConfigFileName);
            }
            else
            {
                File.WriteAllText(ConfigFileName, DefaultConfig, new UTF8Encoding(false));
            }
        }

        private static void RecreateConfigFile()
        {
            if (File.Exists(ConfigFileName))
            {
                File.Copy(ConfigFileName, ConfigFileName + ".bak", true);
            }

            File.Delete(ConfigFileName);
            EnsureConfigFile();
        }

        #endregion

        #region Méthodes publiques

        /// <summary>
        /// Lit une valeur. La valeur par défaut est utilisée si la clé est absente.
        /// </summary>
        public T GetValue<T>(String paramName, T defaultValue = default(T), String section = "Configuration")
        {
            try
            {
                String query = XDoc.Element(section)
                                   .Element(paramName)
                                   .Value;

                return ConvertValue<T>(query);
            }
            catch (Exception)
            {
                Console.WriteLine(string.Format(
                    "La clé {0} de la section {1} n'a pas été trouvée. Valeur par défaut : {2}.",
                    paramName, section, defaultValue));
                return defaultValue;
            }
        }

        private static T ConvertValue<T>(string value)
        {
            return (T)Convert.ChangeType(value, typeof(T));
        }

        /// <summary>
        /// Écrit une valeur dans le fichier de configuration utilisateur.
        /// </summary>
        public bool SetValue<T>(String paramName, T value, String section = "Configuration")
        {
            try
            {
                XElement sectionElement = XDoc.Element(section);
                if (sectionElement == null)
                {
                    sectionElement = new XElement(section);
                    XDoc.Add(sectionElement);
                }

                XElement query = sectionElement.Element(paramName);
                if (query == null)
                {
                    query = new XElement(paramName);
                    sectionElement.Add(query);
                }

                query.Value = value == null ? string.Empty : value.ToString();
                XDoc.Save(ConfigFileName);
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return false;
            }
        }

        public bool HasValue(String paramName, String section = "Configuration")
        {
            return XDoc != null && XDoc.Element(section)?.Element(paramName) != null;
        }

        public List<CoupleParamValeurXml> GetFormatConfigDisplay()
        {
            var listeParametreView = new List<CoupleParamValeurXml>();

            foreach (XElement xmlItem in XDoc.Element("Configuration").Elements())
            {
                listeParametreView.Add(new CoupleParamValeurXml
                {
                    Nom = xmlItem.Name.ToString(),
                    Valeur = xmlItem.Value
                });
            }

            return listeParametreView;
        }

        #endregion
    }

    public class CoupleParamValeurXml
    {
        public string Nom { get; set; }
        public string Valeur { get; set; }
    }
}
