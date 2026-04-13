using System;
using System.Data.Common;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Data;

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

            connObj.StateChange += (s, e) =>
            {
                if (e.CurrentState == ConnectionState.Open)
                {
                    using (var cmd = connObj.CreateCommand())
                    {
                        cmd.CommandText = "PRAGMA foreign_keys = ON;";
                        cmd.ExecuteNonQuery();
                    }
                }
            };

            return connObj;
        }

        public static void EnsureDatabaseAndTables()
        {
            if (!File.Exists(DbPath))
            {
                using (File.Create(DbPath)) { }
            }

            using (var conn = CreateConnection())
            {
                conn.Open();

                using (var fkCmd = conn.CreateCommand())
                {
                    fkCmd.CommandText = "PRAGMA foreign_keys = ON;";
                    fkCmd.ExecuteNonQuery();
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE IF NOT EXISTS Expenses(
                        Id INTEGER PRIMARY KEY AUTOINCREMENT,
                        Date TEXT NOT NULL,
                        Category TEXT NOT NULL,
                        Amount REAL NOT NULL,
                        Description TEXT,
                        UserId INTEGER,
                        FOREIGN KEY(UserId) REFERENCES Users(Id) ON DELETE CASCADE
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

                using (var infoCmd = conn.CreateCommand())
                {
                    infoCmd.CommandText = "PRAGMA table_info('Expenses');";
                    bool hasUserId = false;
                    using (var reader = infoCmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var name = Convert.ToString(reader["name"]);
                            if (string.Equals(name, "UserId", StringComparison.OrdinalIgnoreCase))
                            {
                                hasUserId = true;
                                break;
                            }
                        }
                    }

                    if (!hasUserId)
                    {
                        using (var tx = conn.BeginTransaction())
                        {
                            using (var c = conn.CreateCommand())
                            {
                                c.CommandText = @"CREATE TABLE IF NOT EXISTS Expenses_new(
                                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                                    Date TEXT NOT NULL,
                                    Category TEXT NOT NULL,
                                    Amount REAL NOT NULL,
                                    Description TEXT,
                                    UserId INTEGER,
                                    FOREIGN KEY(UserId) REFERENCES Users(Id) ON DELETE CASCADE
                                );";
                                c.ExecuteNonQuery();
                            }

                            using (var c = conn.CreateCommand())
                            {
                                c.CommandText = "INSERT INTO Expenses_new (Id,Date,Category,Amount,Description) SELECT Id,Date,Category,Amount,Description FROM Expenses;";
                                c.ExecuteNonQuery();
                            }

                            using (var c = conn.CreateCommand())
                            {
                                c.CommandText = "DROP TABLE Expenses;";
                                c.ExecuteNonQuery();
                            }

                            using (var c = conn.CreateCommand())
                            {
                                c.CommandText = "ALTER TABLE Expenses_new RENAME TO Expenses;";
                                c.ExecuteNonQuery();
                            }

                            tx.Commit();
                        }
                    }
                }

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

        public static int? GetUserId(string username)
        {
            using (var conn = CreateConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id FROM Users WHERE Username = @u";
                var p = cmd.CreateParameter(); p.ParameterName = "@u"; p.Value = username; cmd.Parameters.Add(p);
                conn.Open();
                var val = cmd.ExecuteScalar();
                if (val == null || val == DBNull.Value) return null;
                return Convert.ToInt32(val);
            }
        }

        public static DataTable GetAllUsers()
        {
            var dt = new DataTable();
            using (var conn = CreateConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT Id, Username, Role FROM Users ORDER BY Username";
                conn.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    dt.Load(reader);
                }
            }
            return dt;
        }

        public static bool CreateUser(string username, string password, string role)
        {
            using (var conn = CreateConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "INSERT INTO Users (Username,PasswordHash,Role) VALUES (@u,@p,@r)";
                var pu = cmd.CreateParameter(); pu.ParameterName = "@u"; pu.Value = username; cmd.Parameters.Add(pu);
                var pp = cmd.CreateParameter(); pp.ParameterName = "@p"; pp.Value = HashPassword(password); cmd.Parameters.Add(pp);
                var pr = cmd.CreateParameter(); pr.ParameterName = "@r"; pr.Value = role; cmd.Parameters.Add(pr);
                conn.Open();
                try
                {
                    cmd.ExecuteNonQuery();
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        public static bool DeleteUser(int userId)
        {
            using (var conn = CreateConnection())
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "DELETE FROM Users WHERE Id = @id";
                var p = cmd.CreateParameter(); p.ParameterName = "@id"; p.Value = userId; cmd.Parameters.Add(p);
                conn.Open();
                try
                {
                    var affected = cmd.ExecuteNonQuery();
                    return affected > 0;
                }
                catch
                {
                    return false;
                }
            }
        }
    }
}
