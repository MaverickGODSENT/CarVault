using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Text;
using CarVault.Models;
using Dapper;
using Microsoft.Data.Sqlite;

namespace CarVault.Data
{
    public class Database
    {
        private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "carvault.db");
        private static readonly string ConnectionString = $"Data Source={DbPath}";

        public static IDbConnection GetConnection()
        {
            return new SqliteConnection(ConnectionString);
        }

    }
}
