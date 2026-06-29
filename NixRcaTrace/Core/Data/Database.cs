using System;
using System.Data.SQLite;
using System.IO;
using System.Linq;
using Dapper;

namespace NixRcaTrace.Core.Data
{
    public static class Database
    {
        private static readonly string DbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "NixRcaTrace", "local.db");

        private static string ConnectionString => $"Data Source={DbPath};Version=3;";

        public static void Initialize()
        {
            try
            {
                string dir = Path.GetDirectoryName(DbPath);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                if (!File.Exists(DbPath))
                {
                    SQLiteConnection.CreateFile(DbPath);
                }

                using var conn = new SQLiteConnection(ConnectionString);
                conn.Open();

                conn.Execute(@"
                    CREATE TABLE IF NOT EXISTS Settings (
                        Key TEXT PRIMARY KEY,
                        Value TEXT
                    );");

                conn.Execute(@"
                    CREATE TABLE IF NOT EXISTS RcaRecords (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        MacId TEXT NOT NULL,
                        RcaDate TEXT NOT NULL,
                        RootCause TEXT,
                        Engineer TEXT,
                        ActionTaken TEXT,
                        HandoverTo TEXT,
                        Synced INTEGER DEFAULT 0
                    );");

                conn.Execute(@"
                    CREATE TABLE IF NOT EXISTS MaterialRejections (
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        RejectDate TEXT NOT NULL,
                        MaterialCategory TEXT NOT NULL,
                        PartIdentifier TEXT NOT NULL,
                        RejectReason TEXT,
                        Quantity INTEGER,
                        HandoverTo TEXT,
                        Synced INTEGER DEFAULT 0
                    );");
                    
                // Default settings
                if (GetSetting("FirebaseUrl", null) == null)
                {
                   SaveSetting("FirebaseUrl", "https://your-project-default-rtdb.firebaseio.com/");
                }
                if (GetSetting("FirebaseNode", null) == null)
                {
                   SaveSetting("FirebaseNode", "EndToEndTraceability");
                }
                // NixTestTrace secondary node — if set, NixRcaTrace will also scan this node for NG units
                if (GetSetting("NixTestTraceNode", null) == null)
                {
                   SaveSetting("NixTestTraceNode", ""); // Leave empty if NixTestTrace uses same EndToEndTraceability node
                }
            }
            catch (Exception ex)
            {
                Logger.LogError("Database.Initialize", ex);
            }
        }

        public static string GetSetting(string key, string defaultValue)
        {
            using var conn = new SQLiteConnection(ConnectionString);
            var value = conn.QueryFirstOrDefault<string>("SELECT Value FROM Settings WHERE Key = @Key", new { Key = key });
            return value ?? defaultValue;
        }

        public static void SaveSetting(string key, string value)
        {
            using var conn = new SQLiteConnection(ConnectionString);
            conn.Execute("INSERT OR REPLACE INTO Settings (Key, Value) VALUES (@Key, @Value)", new { Key = key, Value = value });
        }
        
        public static SQLiteConnection GetConnection() => new SQLiteConnection(ConnectionString);
    }
}
