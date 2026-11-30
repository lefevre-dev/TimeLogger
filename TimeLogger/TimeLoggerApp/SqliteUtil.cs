using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using TimeLoggerApp.Models;

namespace TimeLoggerApp
{
    public static class SqliteUtil
    {
        /// <summary>
        /// Ouvre une connexion à la base du profil utilisateur et garantit le schéma.
        /// </summary>
        private static SQLiteConnection CreateConnection()
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);

            var connection = new SQLiteConnection(
                $"Data Source={AppPaths.DatabasePath};Version=3;");

            connection.Open();
            CreateDb(connection);
            return connection;
        }

        private static void CreateDb(SQLiteConnection connection)
        {
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText =
                    "PRAGMA busy_timeout=5000;" +
                    "PRAGMA journal_mode=WAL;" +
                    "CREATE TABLE IF NOT EXISTS Data(Date VARCHAR(20), Log TEXT);" +
                    "CREATE TABLE IF NOT EXISTS Report(Date VARCHAR(20), Report TEXT);";
                command.ExecuteNonQuery();
            }
        }

        public static void InsertData(string dateTime, string log)
        {
            using (SQLiteConnection connection = CreateConnection())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Data (Date, Log) VALUES (@date, @log);";
                command.Parameters.AddWithValue("@date", dateTime);
                command.Parameters.AddWithValue("@log", log);
                command.ExecuteNonQuery();
            }
        }

        public static void InsertReport(string dateTime, string report)
        {
            using (SQLiteConnection connection = CreateConnection())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "INSERT INTO Report (Date, Report) VALUES (@date, @report);";
                command.Parameters.AddWithValue("@date", dateTime);
                command.Parameters.AddWithValue("@report", report);
                command.ExecuteNonQuery();
            }
        }

        public static List<DataLog> SelectData()
        {
            var table = new List<DataLog>();

            using (SQLiteConnection connection = CreateConnection())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT Date, Log FROM Data;";
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        table.Add(new DataLog
                        {
                            Date = reader.GetString(0),
                            Log = reader.GetString(1)
                        });
                    }
                }
            }

            return table;
        }

        public static List<DataLog> SelectReportData()
        {
            var table = new List<DataLog>();

            using (SQLiteConnection connection = CreateConnection())
            using (SQLiteCommand command = connection.CreateCommand())
            {
                command.CommandText = "SELECT Date, Report FROM Report;";
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        table.Add(new DataLog
                        {
                            Date = reader.GetString(0),
                            Log = reader.GetString(1)
                        });
                    }
                }
            }

            return table;
        }
    }
}
