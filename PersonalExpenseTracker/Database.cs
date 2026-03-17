using System;
using System.Data.Common;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace PersonalExpenseTracker
{
    internal static class Database
    {
        private static string DbPath
        {
            get
            {
                var dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "App_Data");
                if (!Directory.Exists(dataDir)) Directory.CreateDirectory(dataDir);
                return Path.Combine(dataDir, "expenses.db");
            }
        }

        private static string ConnectionString => $"Data Source={DbPath};Version=3;";

        public static DbConnection CreateConnection()
        {
            var typeName = "System.Data.SQLite.SQLiteConnection, System.Data.SQLite";
            var connType = Type.GetType(typeName);
            if (connType == null)
                throw new InvalidOperationException("SQLite ADO.NET provider (System.Data.SQLite) not found.");

            var connObj = Activator.CreateInstance(connType) as DbConnection;
            if (connObj == null)
                throw new InvalidOperationException("Failed to create SQLite connection instance.");
            connObj.ConnectionString = ConnectionString;
            return connObj;
        }

        public static void EnsureDatabaseAndTables()
        {
            if (!File.Exists(DbPath))
            {
                // create empty file; provider will initialize
                using (File.Create(DbPath)) { }
            }

            using (var conn = CreateConnection())
            {
                conn.Open();
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Expenses(
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Date TEXT NOT NULL,
                        Category TEXT NOT NULL,
                        Amount REAL NOT NULL,
                        Description TEXT
                    );";
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Users(
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Username TEXT NOT NULL UNIQUE,
                        PasswordHash TEXT NOT NULL,
                        Role TEXT NOT NULL
                    );";
                    cmd.ExecuteNonQuery();
                }

                // Ensure default admin user exists (username: admin, password: admin123)
                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(1) FROM Users WHERE Username = @u";
                    var p = cmd.CreateParameter(); p.ParameterName = "@u"; p.Value = "admin"; cmd.Parameters.Add(p);
                    var exists = Convert.ToInt32(cmd.ExecuteScalar());
                    if (exists == 0)
                    {
                        using (var ins = conn.CreateCommand())
                        {
                            ins.CommandText = "INSERT INTO Users (Username,PasswordHash,Role) VALUES (@u,@p,@r)";
                            var pu = ins.CreateParameter(); pu.ParameterName = "@u"; pu.Value = "admin"; ins.Parameters.Add(pu);
                            var pp = ins.CreateParameter(); pp.ParameterName = "@p"; pp.Value = HashPassword("admin123"); ins.Parameters.Add(pp);
                            var pr = ins.CreateParameter(); pr.ParameterName = "@r"; pr.Value = "admin"; ins.Parameters.Add(pr);
                            ins.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        public static string HashPassword(string password)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = Encoding.UTF8.GetBytes(password ?? string.Empty);
                var hash = sha.ComputeHash(bytes);
                return Convert.ToBase64String(hash);
            }
        }

        public static string ValidateUser(string username, string password)
        {
            using (var conn = CreateConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT PasswordHash, Role FROM Users WHERE Username = @u";
                var pu = cmd.CreateParameter(); pu.ParameterName = "@u"; pu.Value = username; cmd.Parameters.Add(pu);
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        var stored = Convert.ToString(reader[0]);
                        var role = Convert.ToString(reader[1]);
                        var hash = HashPassword(password);
                        if (stored == hash) return role;
                    }
                }
            }
            return null;
        }
    }
}
