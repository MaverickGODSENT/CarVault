using CarVault.Models;
using Dapper;
using Microsoft.Data.Sqlite;
using System.Data;
using System.IO;

namespace CarVault.Data
{
    public static class Database
    {

        private static readonly string DbPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "carvault.db");
        private static readonly string ConnectionString = $"Data Source={DbPath}";

        public static IDbConnection GetConnection()
        {
            return new SqliteConnection(ConnectionString);
        }

        public static void InitializeDatabase()
        {
            using var connection = GetConnection();
            connection.Open();

            connection.Execute("PRAGMA foreign_keys = ON;");

            string createVehiclesTable = @"
                CREATE TABLE IF NOT EXISTS Vehicles (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Make TEXT NOT NULL,
                    Model TEXT NOT NULL,
                    Year INTEGER NOT NULL,
                    Engine TEXT,
                    Vin TEXT,
                    LicensePlate TEXT,
                    CurrentMileage INTEGER NOT NULL
                );";

            string createLogsTable = @"
                CREATE TABLE IF NOT EXISTS ServiceLogs (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    VehicleId INTEGER NOT NULL,
                    ServiceDate TEXT NOT NULL,
                    MileageAtService INTEGER NOT NULL,
                    Title TEXT NOT NULL,
                    WorkshopName TEXT,
                    PartsReplaced TEXT,
                    TotalCost REAL NOT NULL,
                    Notes TEXT,
                    FOREIGN KEY(VehicleId) REFERENCES Vehicles(Id) ON DELETE CASCADE
                );";

            connection.Execute(createVehiclesTable);
            connection.Execute(createLogsTable);
        }

        #region Методи за работа с автомобили (Vehicles CRUD)

        public static List<Vehicle> GetAllVehicles()
        {
            using var db = GetConnection();
            return db.Query<Vehicle>("SELECT * FROM Vehicles ORDER BY Make, Model").ToList();
        }

        public static void SaveVehicle(Vehicle vehicle)
        {
            using var db = GetConnection();
            if (vehicle.Id == 0)
            {
                string sql = @"INSERT INTO Vehicles (Make, Model, Year, Engine, Vin, LicensePlate, CurrentMileage) 
                               VALUES (@Make, @Model, @Year, @Engine, @Vin, @LicensePlate, @CurrentMileage);";
                db.Execute(sql, vehicle);
            }
            else
            {
                string sql = @"UPDATE Vehicles 
                               SET Make = @Make, Model = @Model, Year = @Year, Engine = @Engine, 
                                   Vin = @Vin, LicensePlate = @LicensePlate, CurrentMileage = @CurrentMileage 
                               WHERE Id = @Id;";
                db.Execute(sql, vehicle);
            }
        }

        public static void DeleteVehicle(int id)
        {
            using var db = GetConnection();
            db.Execute("DELETE FROM Vehicles WHERE Id = @id", new { id });
        }

        #endregion

        #region Методи за работа със сервизната история (ServiceLogs CRUD)

        public static List<ServiceLog> GetLogsForVehicle(int vehicleId)
        {
            using var db = GetConnection();
            return db.Query<ServiceLog>(
                "SELECT * FROM ServiceLogs WHERE VehicleId = @vehicleId ORDER BY ServiceDate DESC, MileageAtService DESC",
                new { vehicleId }).ToList();
        }

        public static void SaveServiceLog(ServiceLog log)
        {
            using var db = GetConnection();
            if (log.Id == 0)
            {
                string sql = @"INSERT INTO ServiceLogs (VehicleId, ServiceDate, MileageAtService, Title, WorkshopName, PartsReplaced, TotalCost, Notes) 
                               VALUES (@VehicleId, @ServiceDate, @MileageAtService, @Title, @WorkshopName, @PartsReplaced, @TotalCost, @Notes);";
                db.Execute(sql, log);

                db.Execute("UPDATE Vehicles SET CurrentMileage = @MileageAtService WHERE Id = @VehicleId AND CurrentMileage < @MileageAtService", log);
            }
            else
            {
                string sql = @"UPDATE ServiceLogs 
                               SET ServiceDate = @ServiceDate, MileageAtService = @MileageAtService, Title = @Title, 
                                   WorkshopName = @WorkshopName, PartsReplaced = @PartsReplaced, TotalCost = @TotalCost, Notes = @Notes 
                               WHERE Id = @Id;";
                db.Execute(sql, log);
            }
        }

        public static void DeleteServiceLog(int id)
        {
            using var db = GetConnection();
            db.Execute("DELETE FROM ServiceLogs WHERE Id = @id", new { id });
        }

        #endregion
    }
}
