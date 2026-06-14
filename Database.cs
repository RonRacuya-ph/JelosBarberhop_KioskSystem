using System;
using System.IO;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;

namespace JelosBarbershopSystem
{
    public static class Database
    {
        // Database configuration: Sets up file paths and connection string
        private static readonly string appDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        private static readonly string appFolder = Path.Combine(appDataFolder, "JelosBarbershop");
        private static readonly string dbPath = Path.Combine(appFolder, "jelosbarbershop.db");
        private static readonly string connectionString = $"Data Source={dbPath};Version=3;";

        // Track if database has been initialized - CHANGED TO PUBLIC
        public static bool isInitialized = false;

        // Initialize: Creates database folder, file, and tables if they don't exist
        public static void Initialize()
        {
            // Only initialize once per application session
            if (isInitialized) return;

            try
            {
                // Create app folder if it doesn't exist
                if (!Directory.Exists(appFolder))
                {
                    Directory.CreateDirectory(appFolder);
                    Console.WriteLine($"Created app folder: {appFolder}");
                }

                // Check if database file exists
                bool isNewDatabase = !File.Exists(dbPath);

                using (var conn = new SQLiteConnection(connectionString))
                {
                    conn.Open();

                    // For new databases, create all tables
                    if (isNewDatabase)
                    {
                        Console.WriteLine($"Creating new database at: {dbPath}");
                        CreateAllTables(conn);
                        Console.WriteLine("Database created successfully!");
                    }
                    else
                    {
                        // For existing databases, check and migrate schema if needed
                        Console.WriteLine($"Using existing database at: {dbPath}");
                        CheckAndMigrateSchema(conn);
                    }
                }

                isInitialized = true;
                Console.WriteLine($"Database initialized: {isInitialized}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing database: {ex.Message}");
                throw;
            }
        }

        // Create all tables for new database
        private static void CreateAllTables(SQLiteConnection conn)
        {
            using (var cmd = new SQLiteCommand(conn))
            {
                // Create Settings table FIRST (for printer configuration)
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Settings (
    SettingID INTEGER PRIMARY KEY DEFAULT 1,
    PrinterName TEXT,
    Copies INTEGER DEFAULT 1,  -- Changed from 2 to 1 (default 1 copy)
    PaperWidth INTEGER DEFAULT 80,  -- Changed from 360 to 80 (millimeters)
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
);";
                cmd.ExecuteNonQuery();

                // Insert default setting if not exists
                cmd.CommandText = "INSERT OR IGNORE INTO Settings (SettingID) VALUES (1);";
                cmd.ExecuteNonQuery();

                // Create tables if they don't exist (with new schema)
                // Reservations table: Stores all customer bookings and service details
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Reservations (
    ReservationID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerName TEXT,
    ContactNumber TEXT,
    ServiceID INTEGER, -- SINGLE service ID
    AddOnIDs TEXT,     -- Supports multiple addons (comma-separated IDs)
    PackageID INTEGER,
    ChairID INTEGER,
    BarberName TEXT,   -- ADDED: Store barber name directly
    Source TEXT,
    TicketNumber TEXT,
    CreatedAt TEXT,
    PreferredDate TEXT,
    TotalPrice REAL,
    Status TEXT DEFAULT 'Waiting',
    IsPrinted INTEGER DEFAULT 0
);";
                cmd.ExecuteNonQuery();

                // Services table: Stores available barbershop services and prices
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Services (
    ServiceID INTEGER PRIMARY KEY AUTOINCREMENT,
    ServiceName TEXT NOT NULL,
    Price REAL NOT NULL DEFAULT 0
);";
                cmd.ExecuteNonQuery();

                // AddOns table: Stores additional services that can be added to bookings
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS AddOns (
    AddOnID INTEGER PRIMARY KEY AUTOINCREMENT,
    AddOnName TEXT NOT NULL,
    Price REAL NOT NULL DEFAULT 0
);";
                cmd.ExecuteNonQuery();

                // Packages table: Stores bundled service packages and their prices
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Packages (
    PackageID INTEGER PRIMARY KEY AUTOINCREMENT,
    PackageName TEXT NOT NULL,
    Price REAL NOT NULL DEFAULT 0
);";
                cmd.ExecuteNonQuery();

                // Barbers table: Stores barber information
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Barbers (
    BarberID INTEGER PRIMARY KEY AUTOINCREMENT,
    BarberName TEXT NOT NULL,
    ContactNumber TEXT,
    Specialty TEXT
);";
                cmd.ExecuteNonQuery();

                // Chairs table: Fixed 20 chairs with barber assignments and availability
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Chairs (
    ChairID INTEGER PRIMARY KEY CHECK (ChairID BETWEEN 1 AND 20),
    ChairName TEXT,
    BarberName TEXT,
    IsAvailable INTEGER DEFAULT 1
);";
                cmd.ExecuteNonQuery();

                // Check if chairs are already populated
                cmd.CommandText = "SELECT COUNT(*) FROM Chairs";
                int chairCount = Convert.ToInt32(cmd.ExecuteScalar());

                if (chairCount == 0)
                {
                    Console.WriteLine("Pre-populating chairs table...");
                    // Pre-populate with 20 empty chairs: Creates initial chair records
                    for (int i = 1; i <= 20; i++)
                    {
                        cmd.CommandText = @"
INSERT INTO Chairs (ChairID, ChairName, BarberName, IsAvailable) 
VALUES (@ChairID, @ChairName, @BarberName, 1)";

                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@ChairID", i);
                        cmd.Parameters.AddWithValue("@ChairName", DBNull.Value);
                        cmd.Parameters.AddWithValue("@BarberName", DBNull.Value);

                        cmd.ExecuteNonQuery();
                    }
                    Console.WriteLine("Chairs table populated with 20 chairs");
                }

                // Create Configuration table
                cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS Configuration (
    ConfigID INTEGER PRIMARY KEY AUTOINCREMENT,
    ConfigKey TEXT UNIQUE NOT NULL,
    ConfigValue TEXT NOT NULL,
    Description TEXT,
    LastUpdated DATETIME DEFAULT CURRENT_TIMESTAMP
);";
                cmd.ExecuteNonQuery();

                // Check if configuration already has data
                cmd.CommandText = "SELECT COUNT(*) FROM Configuration";
                int configCount = Convert.ToInt32(cmd.ExecuteScalar());

                if (configCount == 0)
                {
                    // Insert default values - QUEUE NUMBER CONFIGS REMOVED
                    cmd.CommandText = @"
INSERT INTO Configuration (ConfigKey, ConfigValue, Description) VALUES
    ('TicketNumberPrefix', 'YY-', 'Ticket number prefix (YY for year)'),
    ('TicketNumberStart', '0001', 'Starting ticket number');";
                    cmd.ExecuteNonQuery();
                    Console.WriteLine("Configuration table populated with default values");
                }
            }
        }

        // Check and migrate schema: Updates old schema to new schema
        private static void CheckAndMigrateSchema(SQLiteConnection conn)
        {
            using (var cmd = new SQLiteCommand(conn))
            {
                // Check if Reservations table exists
                cmd.CommandText = "SELECT name FROM sqlite_master WHERE type='table' AND name='Reservations';";
                var tableExists = cmd.ExecuteScalar() != null;

                if (!tableExists)
                {
                    // Create Reservations table if it doesn't exist
                    cmd.CommandText = @"
CREATE TABLE Reservations (
    ReservationID INTEGER PRIMARY KEY AUTOINCREMENT,
    CustomerName TEXT,
    ContactNumber TEXT,
    ServiceID INTEGER,
    AddOnIDs TEXT,
    PackageID INTEGER,
    ChairID INTEGER,
    BarberName TEXT,
    Source TEXT,
    TicketNumber TEXT,
    CreatedAt TEXT,
    PreferredDate TEXT,
    TotalPrice REAL,
    Status TEXT DEFAULT 'Waiting',
    IsPrinted INTEGER DEFAULT 0
);";
                    cmd.ExecuteNonQuery();
                    return;
                }

                // First, check what columns exist
                List<string> existingColumns = new List<string>();
                cmd.CommandText = "PRAGMA table_info(Reservations);";
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string columnName = reader.GetString(1);
                        existingColumns.Add(columnName);
                    }
                }

                bool hasServiceID = existingColumns.Contains("ServiceID");
                bool hasServiceIDs = existingColumns.Contains("ServiceIDs");
                bool hasAddOnIDs = existingColumns.Contains("AddOnIDs");
                bool hasStatus = existingColumns.Contains("Status");
                bool hasIsPrinted = existingColumns.Contains("IsPrinted");
                bool hasBarberName = existingColumns.Contains("BarberName");

                // Migrate from ServiceIDs to ServiceID (multiple to single service)
                if (hasServiceIDs && !hasServiceID)
                {
                    try
                    {
                        // First, add the new ServiceID column
                        cmd.CommandText = "ALTER TABLE Reservations ADD COLUMN ServiceID INTEGER;";
                        cmd.ExecuteNonQuery();

                        // Copy data from ServiceIDs to ServiceID
                        cmd.CommandText = @"
UPDATE Reservations 
SET ServiceID = CAST(
    CASE 
        WHEN instr(ServiceIDs, ',') > 0 THEN 
            substr(ServiceIDs, 1, instr(ServiceIDs, ',') - 1)
        ELSE 
            ServiceIDs
    END AS INTEGER)
WHERE ServiceIDs IS NOT NULL AND ServiceIDs != '';";
                        cmd.ExecuteNonQuery();

                        // Remove the old ServiceIDs column
                        cmd.CommandText = "ALTER TABLE Reservations DROP COLUMN ServiceIDs;";
                        cmd.ExecuteNonQuery();

                        Console.WriteLine("Database migrated: ServiceIDs converted to ServiceID for single service");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error migrating ServiceIDs to ServiceID: {ex.Message}");
                    }
                }

                // Ensure AddOnIDs column exists
                if (!hasAddOnIDs)
                {
                    try
                    {
                        cmd.CommandText = "ALTER TABLE Reservations ADD COLUMN AddOnIDs TEXT;";
                        cmd.ExecuteNonQuery();
                        Console.WriteLine("Database migrated: Added AddOnIDs column");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error adding AddOnIDs column: {ex.Message}");
                    }
                }

                // Add Status column if missing
                if (!hasStatus)
                {
                    try
                    {
                        cmd.CommandText = "ALTER TABLE Reservations ADD COLUMN Status TEXT DEFAULT 'Waiting';";
                        cmd.ExecuteNonQuery();
                        Console.WriteLine("Database migrated: Added Status column");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error adding Status column: {ex.Message}");
                    }
                }

                // Add IsPrinted column if missing
                if (!hasIsPrinted)
                {
                    try
                    {
                        cmd.CommandText = "ALTER TABLE Reservations ADD COLUMN IsPrinted INTEGER DEFAULT 0;";
                        cmd.ExecuteNonQuery();
                        Console.WriteLine("Database migrated: Added IsPrinted column");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error adding IsPrinted column: {ex.Message}");
                    }
                }

                // Add BarberName column if missing
                if (!hasBarberName)
                {
                    try
                    {
                        cmd.CommandText = "ALTER TABLE Reservations ADD COLUMN BarberName TEXT;";
                        cmd.ExecuteNonQuery();
                        Console.WriteLine("Database migrated: Added BarberName column");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error adding BarberName column: {ex.Message}");
                    }
                }
            }
        }

        // ===== Get connection with auto-initialization =====
        public static SQLiteConnection GetConnection()
        {
            // Initialize database if not already done
            if (!isInitialized)
            {
                Initialize();
            }

            var conn = new SQLiteConnection(connectionString);
            conn.Open();
            return conn;
        }

        // ===== Printer Settings Methods =====

        // Get printer name from settings
        public static string GetPrinterName()
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT PrinterName FROM Settings WHERE SettingID = 1", conn))
            {
                var result = cmd.ExecuteScalar();
                if (result != null && result != DBNull.Value)
                {
                    return result.ToString();
                }
            }
            return "";
        }

        // Save printer name to settings
        public static void SavePrinterName(string printerName)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                "UPDATE Settings SET PrinterName = @PrinterName, UpdatedAt = CURRENT_TIMESTAMP WHERE SettingID = 1", conn))
            {
                cmd.Parameters.AddWithValue("@PrinterName", printerName);
                cmd.ExecuteNonQuery();
            }
        }

        // Get printer settings (all fields)
        public static Dictionary<string, object> GetPrinterSettings()
        {
            var settings = new Dictionary<string, object>
            {
                { "PrinterName", "" },
                { "Copies", 1 },  // Changed from 2 to 1
                { "PaperWidth", 80 }  // Changed from 360 to 80 (millimeters)
            };

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT PrinterName, Copies, PaperWidth FROM Settings WHERE SettingID = 1", conn))
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    if (reader["PrinterName"] != DBNull.Value)
                        settings["PrinterName"] = reader["PrinterName"].ToString();

                    if (reader["Copies"] != DBNull.Value)
                    {
                        int copies = Convert.ToInt32(reader["Copies"]);
                        settings["Copies"] = Math.Max(1, Math.Min(5, copies)); // Ensure 1-5 range
                    }

                    if (reader["PaperWidth"] != DBNull.Value)
                    {
                        int width = Convert.ToInt32(reader["PaperWidth"]);
                        // Convert old 360 value to 80mm if needed
                        if (width == 360)
                        {
                            width = 80;
                            // Auto-update the database
                            SavePrinterSettings(settings["PrinterName"].ToString(),
                                              (int)settings["Copies"],
                                              width);
                        }
                        settings["PaperWidth"] = width;
                    }
                }
            }

            return settings;
        }

        // Save all printer settings
        public static void SavePrinterSettings(string printerName, int copies = 1, int paperWidth = 80)
        {
            // Validate copies
            copies = Math.Max(1, Math.Min(5, copies));

            // Validate paper width (only allow standard receipt widths)
            if (paperWidth != 58 && paperWidth != 80 && paperWidth != 112)
            {
                paperWidth = 80; // Default to standard 80mm
            }

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                "UPDATE Settings SET PrinterName = @PrinterName, Copies = @Copies, PaperWidth = @PaperWidth, UpdatedAt = CURRENT_TIMESTAMP WHERE SettingID = 1", conn))
            {
                cmd.Parameters.AddWithValue("@PrinterName", printerName);
                cmd.Parameters.AddWithValue("@Copies", copies);
                cmd.Parameters.AddWithValue("@PaperWidth", paperWidth);
                int rowsAffected = cmd.ExecuteNonQuery();
                Console.WriteLine($"Saved printer settings: {printerName}, copies: {copies}, width: {paperWidth}mm. Rows affected: {rowsAffected}");
            }
        }

        // Verify printer settings were saved
        public static void VerifyPrinterSettings()
        {
            try
            {
                var settings = GetPrinterSettings();
                Console.WriteLine($"Verifying printer settings - Printer: {settings["PrinterName"]}, Copies: {settings["Copies"]}, PaperWidth: {settings["PaperWidth"]}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error verifying printer settings: {ex.Message}");
            }
        }

        // ===== Add Reservation =====
        public static void AddReservation(
            string customerName,
            string contactNumber,
            int? serviceId,
            string addonIDs,
            int? packageId,
            int? chairId,
            string barberName,
            string source,
            string ticketNumber,
            DateTime dateCreated,
            decimal totalPrice)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
INSERT INTO Reservations 
(CustomerName, ContactNumber, ServiceID, AddOnIDs, PackageID, ChairID, BarberName, Source, TicketNumber, CreatedAt, TotalPrice, Status)
VALUES (@CustomerName, @ContactNumber, @ServiceID, @AddOnIDs, @PackageID, @ChairID, @BarberName, @Source, @TicketNumber, @CreatedAt, @TotalPrice, 'Waiting');
", conn))
            {
                cmd.Parameters.AddWithValue("@CustomerName", customerName);
                cmd.Parameters.AddWithValue("@ContactNumber", contactNumber);
                cmd.Parameters.AddWithValue("@ServiceID", serviceId ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@AddOnIDs", addonIDs ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@PackageID", packageId ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@ChairID", chairId ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@BarberName", barberName ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Source", source);
                cmd.Parameters.AddWithValue("@TicketNumber", ticketNumber);
                cmd.Parameters.AddWithValue("@CreatedAt", dateCreated.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("@TotalPrice", totalPrice);

                cmd.ExecuteNonQuery();
            }
        }

        // ===== Generate Ticket =====
        public static string GenerateNextTicketNumber()
        {
            try
            {
                Console.WriteLine($"DEBUG Database.GenerateNextTicketNumber() called at {DateTime.Now:HH:mm:ss.fff}");

                // Use ConfigurationManager instead of hardcoded format
                string ticket = ConfigurationManager.GenerateNextTicketNumber();

                Console.WriteLine($"DEBUG Database.GenerateNextTicketNumber() returning: {ticket}");
                return ticket;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating ticket number via ConfigurationManager: {ex.Message}");
                // Fallback to old format if ConfigurationManager fails
                return "T" + DateTime.Now.ToString("yyMMddHHmmss");
            }
        }

        // ===== Get Prices =====
        public static decimal GetServicePrice(int serviceId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT Price FROM Services WHERE ServiceID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", serviceId);
                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToDecimal(result) : 0;
            }
        }

        public static decimal GetServicesTotalPrice(int? serviceId)
        {
            if (!serviceId.HasValue) return 0;
            return GetServicePrice(serviceId.Value);
        }

        public static decimal GetPackagePrice(int? packageId)
        {
            if (!packageId.HasValue) return 0;

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT Price FROM Packages WHERE PackageID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", packageId.Value);
                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToDecimal(result) : 0;
            }
        }

        public static decimal GetAddonsPrice(string addonIds)
        {
            if (string.IsNullOrEmpty(addonIds)) return 0;

            decimal total = 0;
            var ids = addonIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            using (var conn = GetConnection())
            {
                foreach (var idStr in ids)
                {
                    if (int.TryParse(idStr.Trim(), out int addonId))
                    {
                        using (var cmd = new SQLiteCommand("SELECT Price FROM AddOns WHERE AddOnID=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", addonId);
                            object result = cmd.ExecuteScalar();
                            if (result != null) total += Convert.ToDecimal(result);
                        }
                    }
                }
            }
            return total;
        }

        // ===== Get Names =====
        public static string GetServiceName(int serviceId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT ServiceName FROM Services WHERE ServiceID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", serviceId);
                object result = cmd.ExecuteScalar();
                return result != null ? result.ToString() : "";
            }
        }

        public static string GetServiceNames(int? serviceId)
        {
            if (!serviceId.HasValue) return "";
            return GetServiceName(serviceId.Value);
        }

        // NEW: Get service name with price
        public static string GetServiceNameWithPrice(int? serviceId)
        {
            if (!serviceId.HasValue) return "";

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT ServiceName, Price FROM Services WHERE ServiceID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", serviceId.Value);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string name = reader["ServiceName"].ToString();
                        decimal price = Convert.ToDecimal(reader["Price"]);
                        return $"{name} - ₱{price:F2}";
                    }
                }
            }
            return "";
        }

        public static string GetPackageName(int? packageId)
        {
            if (!packageId.HasValue) return "";
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT PackageName FROM Packages WHERE PackageID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", packageId.Value);
                object result = cmd.ExecuteScalar();
                return result != null ? result.ToString() : "";
            }
        }

        public static string GetPackageNameWithPrice(int? packageId)
        {
            if (!packageId.HasValue) return "";
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT PackageName, Price FROM Packages WHERE PackageID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", packageId.Value);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string name = reader["PackageName"].ToString();
                        decimal price = Convert.ToDecimal(reader["Price"]);
                        return $"{name} - ₱{price:F2}";
                    }
                }
            }
            return "";
        }

        public static string GetAddonNames(string addonIds)
        {
            if (string.IsNullOrEmpty(addonIds)) return "";

            List<string> names = new List<string>();
            var ids = addonIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            using (var conn = GetConnection())
            {
                foreach (var idStr in ids)
                {
                    if (int.TryParse(idStr.Trim(), out int addonId))
                    {
                        using (var cmd = new SQLiteCommand("SELECT AddOnName FROM AddOns WHERE AddOnID=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", addonId);
                            object result = cmd.ExecuteScalar();
                            if (result != null && !string.IsNullOrWhiteSpace(result.ToString()))
                                names.Add(result.ToString());
                        }
                    }
                }
            }
            return string.Join(", ", names);
        }

        // Optimized method to get addon names in one query
        public static string GetAddonNamesOptimized(string addonIds)
        {
            if (string.IsNullOrEmpty(addonIds)) return "";

            var names = new List<string>();
            var ids = addonIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            if (ids.Length == 0) return "";

            using (var conn = GetConnection())
            {
                // Create a parameterized query with all IDs
                string placeholders = string.Join(",", ids.Select((_, i) => $"@id{i}"));
                string sql = $"SELECT AddOnName FROM AddOns WHERE AddOnID IN ({placeholders}) ORDER BY AddOnName";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    for (int i = 0; i < ids.Length; i++)
                    {
                        if (int.TryParse(ids[i].Trim(), out int addonId))
                        {
                            cmd.Parameters.AddWithValue($"@id{i}", addonId);
                        }
                    }

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string name = reader["AddOnName"].ToString();
                            if (!string.IsNullOrWhiteSpace(name))
                                names.Add(name);
                        }
                    }
                }
            }
            return string.Join(", ", names);
        }

        public static string GetAddonNamesWithPrices(string addonIds)
        {
            if (string.IsNullOrEmpty(addonIds)) return "";

            List<string> names = new List<string>();
            var ids = addonIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

            using (var conn = GetConnection())
            {
                foreach (var idStr in ids)
                {
                    if (int.TryParse(idStr.Trim(), out int addonId))
                    {
                        using (var cmd = new SQLiteCommand("SELECT AddOnName, Price FROM AddOns WHERE AddOnID=@id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", addonId);
                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    string name = reader["AddOnName"].ToString();
                                    decimal price = Convert.ToDecimal(reader["Price"]);
                                    names.Add($"{name} - ₱{price:F2}");
                                }
                            }
                        }
                    }
                }
            }
            return string.Join(", ", names);
        }

        // ===== Chairs =====
        public static string GetChairText(int chairID)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT ChairName FROM Chairs WHERE ChairID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", chairID);
                object result = cmd.ExecuteScalar();
                return result != null ? result.ToString() : "";
            }
        }

        public static string GetChairBarber(int chairID)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT BarberName FROM Chairs WHERE ChairID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", chairID);
                object result = cmd.ExecuteScalar();
                return result != null ? result.ToString() : "";
            }
        }

        // New method: Get chair display text with barber
        public static string GetChairDisplayText(int chairID)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT ChairName, BarberName FROM Chairs WHERE ChairID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", chairID);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string chairName = reader["ChairName"]?.ToString() ?? $"Chair {chairID}";
                        string barberName = reader["BarberName"]?.ToString() ?? "No Barber";
                        return $"{chairName} – {barberName}";
                    }
                }
            }
            return $"Chair {chairID} – No Barber";
        }

        // ===== Load Lists for Kiosk =====
        public static List<Dictionary<string, object>> LoadServices()
        {
            return GetList("SELECT ServiceID, ServiceName, Price FROM Services ORDER BY ServiceName");
        }

        public static List<Dictionary<string, object>> LoadPackages()
        {
            return GetList("SELECT PackageID, PackageName, Price FROM Packages ORDER BY PackageName");
        }

        public static List<Dictionary<string, object>> LoadAddons()
        {
            return GetList("SELECT AddOnID, AddOnName, Price FROM AddOns ORDER BY AddOnName");
        }

        public static List<Dictionary<string, object>> LoadChairs()
        {
            // MODIFIED: Only show chairs 1-8
            return GetList("SELECT ChairID, ChairName, BarberName, IsAvailable FROM Chairs WHERE ChairID BETWEEN 1 AND 8 ORDER BY ChairID");
        }

        public static List<Dictionary<string, object>> LoadBarbers()
        {
            return GetList("SELECT BarberID, BarberName, ContactNumber, Specialty FROM Barbers ORDER BY BarberName");
        }

        // Get list: Generic method to retrieve records from any query
        public static List<Dictionary<string, object>> GetList(string query)
        {
            List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(query, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    Dictionary<string, object> row = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                        row[reader.GetName(i)] = reader.GetValue(i);
                    list.Add(row);
                }
            }
            return list;
        }

        // ===== Barber Limit Methods =====

        public static int GetBarberReservationCount(string barberName, DateTime date)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
        SELECT COUNT(*) 
        FROM Reservations r
        JOIN Chairs c ON r.ChairID = c.ChairID
        WHERE c.BarberName = @BarberName
        AND date(r.CreatedAt) = @Date
        AND r.Status NOT IN ('Done', 'Cancelled')  -- CHANGED: Exclude Done AND Cancelled
        ", conn))
            {
                cmd.Parameters.AddWithValue("@BarberName", barberName);
                cmd.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));
                object result = cmd.ExecuteScalar();
                return result != null ? Convert.ToInt32(result) : 0;
            }
        }

        public static bool IsBarberAtLimit(string barberName, DateTime date)
        {
            int count = GetBarberReservationCount(barberName, date);
            return count >= 5;
        }

        public static Dictionary<string, int> GetAllBarberReservationCounts(DateTime date)
        {
            var counts = new Dictionary<string, int>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
        SELECT 
            c.BarberName,
            COUNT(r.ReservationID) AS ReservationCount
        FROM Chairs c
        LEFT JOIN Reservations r ON c.ChairID = r.ChairID 
            AND date(r.CreatedAt) = @Date
            AND r.Status NOT IN ('Done', 'Cancelled')  -- CHANGED: Exclude Done AND Cancelled
        WHERE c.BarberName IS NOT NULL
        GROUP BY c.BarberName
        ORDER BY c.BarberName", conn))
            {
                cmd.Parameters.AddWithValue("@Date", date.ToString("yyyy-MM-dd"));

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string barberName = reader["BarberName"].ToString();
                        int count = Convert.ToInt32(reader["ReservationCount"]);
                        counts[barberName] = count;
                    }
                }
            }

            return counts;
        }

        public static List<Dictionary<string, object>> LoadAvailableChairs(DateTime date)
        {
            var chairs = new List<Dictionary<string, object>>();
            var barberCounts = GetAllBarberReservationCounts(date);

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT ChairID, ChairName, BarberName, IsAvailable FROM Chairs WHERE ChairID BETWEEN 1 AND 8 ORDER BY ChairID", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var row = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                        row[reader.GetName(i)] = reader.GetValue(i);

                    string barberName = row["BarberName"]?.ToString() ?? "";
                    int reservationCount = barberCounts.ContainsKey(barberName) ? barberCounts[barberName] : 0;
                    bool isAtLimit = reservationCount >= 5;
                    bool isAvailable = Convert.ToBoolean(row["IsAvailable"] ?? true);

                    row["ReservationCount"] = reservationCount;
                    row["IsAtLimit"] = isAtLimit;
                    row["IsAvailable"] = isAvailable && !isAtLimit;

                    chairs.Add(row);
                }
            }

            return chairs;
        }

        // ===== Reservation Status Management =====
        public static void UpdateReservationStatus(int reservationId, string status)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("UPDATE Reservations SET Status = @Status WHERE ReservationID = @ReservationID", conn))
            {
                cmd.Parameters.AddWithValue("@Status", status);
                cmd.Parameters.AddWithValue("@ReservationID", reservationId);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteReservation(int reservationId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("DELETE FROM Reservations WHERE ReservationID = @ReservationID", conn))
            {
                cmd.Parameters.AddWithValue("@ReservationID", reservationId);
                cmd.ExecuteNonQuery();
            }
        }

        // ===== NEW METHODS =====

        public static void UpdateReservationStatusByTicket(string ticketNumber, string status)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                "UPDATE Reservations SET Status = @Status WHERE TicketNumber = @TicketNumber", conn))
            {
                cmd.Parameters.AddWithValue("@Status", status);
                cmd.Parameters.AddWithValue("@TicketNumber", ticketNumber);
                cmd.ExecuteNonQuery();
            }
        }

        public static Dictionary<string, string> GetOngoingServices()
        {
            var ongoingServices = new Dictionary<string, string>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                "SELECT ChairID, TicketNumber FROM Reservations WHERE Status = 'Ongoing' ORDER BY ChairID", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    string chairId = reader["ChairID"].ToString();
                    string ticketNumber = reader["TicketNumber"].ToString();
                    ongoingServices[chairId] = ticketNumber;
                }
            }

            return ongoingServices;
        }

        public static List<string> GetNextTicketsForChair(int chairId, int limit = 5)
        {
            var nextTickets = new List<string>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                @"SELECT TicketNumber FROM Reservations 
                  WHERE Status = 'Waiting' AND ChairID = @ChairId
                  ORDER BY CreatedAt LIMIT @Limit", conn))
            {
                cmd.Parameters.AddWithValue("@ChairId", chairId);
                cmd.Parameters.AddWithValue("@Limit", limit);

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        nextTickets.Add(reader["TicketNumber"].ToString());
                    }
                }
            }

            return nextTickets;
        }

        public static string GetOngoingTicketForChair(int chairId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                "SELECT TicketNumber FROM Reservations WHERE Status = 'Ongoing' AND ChairID = @ChairId LIMIT 1", conn))
            {
                cmd.Parameters.AddWithValue("@ChairId", chairId);
                var result = cmd.ExecuteScalar();
                return result?.ToString();
            }
        }

        public static void CompleteAllOngoingServices()
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(
                "UPDATE Reservations SET Status = 'Done' WHERE Status = 'Ongoing'", conn))
            {
                cmd.ExecuteNonQuery();
            }
        }

        // ===== Get Reservation Details =====
        public static Dictionary<string, object> GetReservationDetails(int reservationId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT 
                    r.*,
                    s.ServiceName,
                    c.ChairName,
                    c.BarberName,
                    p.PackageName
                FROM Reservations r
                LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                LEFT JOIN Packages p ON r.PackageID = p.PackageID
                WHERE r.ReservationID = @ReservationID", conn))
            {
                cmd.Parameters.AddWithValue("@ReservationID", reservationId);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        var details = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++)
                            details[reader.GetName(i)] = reader.GetValue(i);

                        if (details.ContainsKey("AddOnIDs") && details["AddOnIDs"] != DBNull.Value)
                        {
                            string addonIds = details["AddOnIDs"].ToString();
                            details["AddOnNames"] = GetAddonNamesOptimized(addonIds);
                            details["AddOnNamesWithPrices"] = GetAddonNamesWithPrices(addonIds);
                        }

                        return details;
                    }
                }
            }
            return null;
        }

        // ===== Get Today's Reservations =====
        public static List<Dictionary<string, object>> GetTodayReservations()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            var reservations = new List<Dictionary<string, object>>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT 
                    r.*,
                    s.ServiceName,
                    c.ChairName,
                    c.BarberName,
                    p.PackageName
                FROM Reservations r
                LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                LEFT JOIN Packages p ON r.PackageID = p.PackageID
                WHERE date(r.CreatedAt) = @Today
                ORDER BY r.CreatedAt DESC", conn))
            {
                cmd.Parameters.AddWithValue("@Today", today);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var reservation = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++)
                            reservation[reader.GetName(i)] = reader.GetValue(i);

                        if (reservation.ContainsKey("AddOnIDs") && reservation["AddOnIDs"] != DBNull.Value)
                        {
                            string addonIds = reservation["AddOnIDs"].ToString();
                            reservation["AddOnNames"] = GetAddonNamesOptimized(addonIds);
                        }

                        reservations.Add(reservation);
                    }
                }
            }

            return reservations;
        }

        // ===== Get Reports Data =====
        public static List<Dictionary<string, object>> GetReportsData(DateTime fromDate, DateTime toDate)
        {
            var reports = new List<Dictionary<string, object>>();

            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT 
                    r.ReservationID,
                    r.CustomerName,
                    r.ContactNumber,
                    r.ServiceID,
                    s.ServiceName,
                    r.AddOnIDs,
                    r.PackageID,
                    r.TicketNumber,
                    r.TotalPrice,
                    r.CreatedAt,
                    r.Status,
                    c.BarberName
                FROM Reservations r
                LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                WHERE r.CreatedAt BETWEEN @FromDate AND @ToDate
                ORDER BY r.CreatedAt DESC", conn))
            {
                cmd.Parameters.AddWithValue("@FromDate", fromDate.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@ToDate", toDate.ToString("yyyy-MM-dd 23:59:59"));

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var report = new Dictionary<string, object>();
                        for (int i = 0; i < reader.FieldCount; i++)
                            report[reader.GetName(i)] = reader.GetValue(i);

                        if (report.ContainsKey("AddOnIDs") && report["AddOnIDs"] != DBNull.Value)
                        {
                            string addonIds = report["AddOnIDs"].ToString();
                            report["AddOnNames"] = GetAddonNamesOptimized(addonIds);
                        }

                        if (report.ContainsKey("PackageID") && report["PackageID"] != DBNull.Value)
                        {
                            int packageId = Convert.ToInt32(report["PackageID"]);
                            report["PackageName"] = GetPackageName(packageId);
                        }

                        reports.Add(report);
                    }
                }
            }

            return reports;
        }

        // ===== Get Statistics =====
        public static Dictionary<string, object> GetStatistics(DateTime fromDate, DateTime toDate)
        {
            var stats = new Dictionary<string, object>();

            using (var conn = GetConnection())
            {
                // Total reservations
                using (var cmd = new SQLiteCommand(@"
                    SELECT COUNT(*) as TotalReservations
                    FROM Reservations 
                    WHERE CreatedAt BETWEEN @FromDate AND @ToDate
                    AND Status = 'Done'", conn))
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDate.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@ToDate", toDate.ToString("yyyy-MM-dd 23:59:59"));

                    object result = cmd.ExecuteScalar();
                    stats["TotalReservations"] = result != null ? Convert.ToInt32(result) : 0;
                }

                // Total income
                using (var cmd = new SQLiteCommand(@"
                    SELECT COALESCE(SUM(TotalPrice), 0) as TotalIncome
                    FROM Reservations 
                    WHERE CreatedAt BETWEEN @FromDate AND @ToDate
                    AND Status = 'Done'", conn))
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDate.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@ToDate", toDate.ToString("yyyy-MM-dd 23:59:59"));

                    object result = cmd.ExecuteScalar();
                    stats["TotalIncome"] = result != null ? Convert.ToDecimal(result) : 0;
                }

                // Services distribution
                var serviceStats = new Dictionary<string, int>();

                using (var cmd = new SQLiteCommand(@"
                    SELECT 
                        s.ServiceName,
                        COUNT(r.ReservationID) as ServiceCount
                    FROM Reservations r
                    LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                    WHERE r.CreatedAt BETWEEN @FromDate AND @ToDate
                    AND r.Status = 'Done'
                    AND s.ServiceName IS NOT NULL
                    GROUP BY s.ServiceName
                    ORDER BY ServiceCount DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@FromDate", fromDate.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@ToDate", toDate.ToString("yyyy-MM-dd 23:59:59"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string serviceName = reader["ServiceName"].ToString();
                            int serviceCount = Convert.ToInt32(reader["ServiceCount"]);
                            if (!string.IsNullOrEmpty(serviceName))
                            {
                                serviceStats[serviceName] = serviceCount;
                            }
                        }
                    }
                }

                stats["ServiceDistribution"] = serviceStats;
            }

            return stats;
        }

        #region NEW: Done Reservations Management Methods

        // Get count of done reservations
        public static int GetDoneReservationsCount()
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SQLiteCommand(
                    "SELECT COUNT(*) FROM Reservations WHERE Status = 'Done'", conn))
                {
                    object result = cmd.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting done reservations count: {ex.Message}");
                return 0;
            }
        }

        // Get done reservations for export
        public static List<Dictionary<string, object>> GetDoneReservationsForExport()
        {
            var reservations = new List<Dictionary<string, object>>();

            try
            {
                using (var conn = GetConnection())
                {
                    string query = @"
                        SELECT 
                            r.ReservationID,
                            r.CustomerName,
                            r.ContactNumber,
                            r.TicketNumber,
                            COALESCE(c.ChairName, '-') AS ChairName,
                            COALESCE(c.BarberName, r.BarberName, '-') AS BarberName,
                            s.ServiceName,
                            r.AddOnIDs,
                            COALESCE(p.PackageName, '-') AS PackageName,
                            r.TotalPrice,
                            r.CreatedAt,
                            r.PreferredDate,
                            r.Source,
                            r.Status
                        FROM Reservations r
                        LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                        LEFT JOIN Packages p ON r.PackageID = p.PackageID
                        LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                        WHERE r.Status = 'Done'
                        ORDER BY r.CreatedAt DESC";

                    using (var cmd = new SQLiteCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var reservation = new Dictionary<string, object>();
                            for (int i = 0; i < reader.FieldCount; i++)
                            {
                                reservation[reader.GetName(i)] = reader.GetValue(i);
                            }

                            // Add addon names
                            if (reservation.ContainsKey("AddOnIDs") && reservation["AddOnIDs"] != DBNull.Value)
                            {
                                string addonIds = reservation["AddOnIDs"].ToString();
                                reservation["AddOnNames"] = GetAddonNamesOptimized(addonIds);
                            }
                            else
                            {
                                reservation["AddOnNames"] = "-";
                            }

                            reservations.Add(reservation);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting done reservations for export: {ex.Message}");
            }

            return reservations;
        }

        // Archive done reservations (optional - you can choose to delete or keep them)
        public static bool ArchiveDoneReservations()
        {
            try
            {
                int doneCount = GetDoneReservationsCount();

                if (doneCount == 0)
                {
                    Console.WriteLine("No done reservations to archive.");
                    return true;
                }

                // Create archive folder if it doesn't exist
                string archiveFolder = Path.Combine(appFolder, "Archives");
                if (!Directory.Exists(archiveFolder))
                {
                    Directory.CreateDirectory(archiveFolder);
                }

                // Generate archive file name
                string archiveFileName = $"Reservations_Archive_{DateTime.Now:yyyyMMdd_HHmmss}.sql";
                string archivePath = Path.Combine(archiveFolder, archiveFileName);

                // Export to SQL format
                ExportReservationsToSQL(archivePath);

                // Optionally delete the done reservations after archiving
                // Uncomment the next line if you want to delete after archiving
                // DeleteDoneReservations();

                Console.WriteLine($"Archived {doneCount} done reservations to: {archivePath}");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error archiving done reservations: {ex.Message}");
                return false;
            }
        }

        // Export reservations to SQL format
        private static void ExportReservationsToSQL(string filePath)
        {
            try
            {
                using (var writer = new StreamWriter(filePath))
                {
                    writer.WriteLine("-- Jelo's Barbershop Reservations Archive");
                    writer.WriteLine($"-- Export Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine("-- This file contains all reservations with 'Done' status");
                    writer.WriteLine();

                    var reservations = GetDoneReservationsForExport();
                    writer.WriteLine($"-- Total Records: {reservations.Count}");
                    writer.WriteLine();

                    foreach (var reservation in reservations)
                    {
                        writer.WriteLine("INSERT INTO Reservations_Archive (");
                        writer.WriteLine("    CustomerName, ContactNumber, ServiceID, AddOnIDs, PackageID,");
                        writer.WriteLine("    ChairID, BarberName, Source, TicketNumber, CreatedAt,");
                        writer.WriteLine("    PreferredDate, TotalPrice, Status, IsPrinted");
                        writer.WriteLine(") VALUES (");

                        // Write values
                        string customerName = EscapeSQL(reservation["CustomerName"]?.ToString() ?? "");
                        string contactNumber = EscapeSQL(reservation["ContactNumber"]?.ToString() ?? "");
                        string ticketNumber = EscapeSQL(reservation["TicketNumber"]?.ToString() ?? "");
                        string chairName = EscapeSQL(reservation["ChairName"]?.ToString() ?? "");
                        string barberName = EscapeSQL(reservation["BarberName"]?.ToString() ?? "");
                        string serviceName = EscapeSQL(reservation["ServiceName"]?.ToString() ?? "");
                        string addonNames = EscapeSQL(reservation["AddOnNames"]?.ToString() ?? "-");
                        string packageName = EscapeSQL(reservation["PackageName"]?.ToString() ?? "-");
                        string totalPrice = reservation.ContainsKey("TotalPrice") ?
                                           reservation["TotalPrice"].ToString() : "0";
                        string createdAt = EscapeSQL(reservation["CreatedAt"]?.ToString() ?? DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                        string preferredDate = EscapeSQL(reservation["PreferredDate"]?.ToString() ?? "");
                        string source = EscapeSQL(reservation["Source"]?.ToString() ?? "");
                        string status = "Done";

                        writer.WriteLine($"    '{customerName}', '{contactNumber}', NULL, '{addonNames}', NULL,");
                        writer.WriteLine($"    NULL, '{barberName}', '{source}', '{ticketNumber}', '{createdAt}',");
                        writer.WriteLine($"    '{preferredDate}', {totalPrice}, '{status}', 0");
                        writer.WriteLine(");");
                        writer.WriteLine();
                    }

                    writer.WriteLine("-- End of archive");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error exporting to SQL: {ex.Message}");
                throw;
            }
        }

        // Helper method to escape SQL strings
        private static string EscapeSQL(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            return input.Replace("'", "''");
        }

        // Delete done reservations (use with caution!)
        public static int DeleteDoneReservations()
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SQLiteCommand("DELETE FROM Reservations WHERE Status = 'Done'", conn))
                {
                    int rowsAffected = cmd.ExecuteNonQuery();
                    Console.WriteLine($"Deleted {rowsAffected} done reservations from database.");
                    return rowsAffected;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error deleting done reservations: {ex.Message}");
                return 0;
            }
        }

        // Get oldest done reservation date
        public static DateTime? GetOldestDoneReservationDate()
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SQLiteCommand(
                    "SELECT MIN(CreatedAt) FROM Reservations WHERE Status = 'Done'", conn))
                {
                    object result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value)
                    {
                        if (DateTime.TryParse(result.ToString(), out DateTime date))
                        {
                            return date;
                        }
                    }
                    return null;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting oldest done reservation date: {ex.Message}");
                return null;
            }
        }

        // Get done reservations older than specified days
        public static List<Dictionary<string, object>> GetOldDoneReservations(int daysOld)
        {
            var oldReservations = new List<Dictionary<string, object>>();

            try
            {
                using (var conn = GetConnection())
                {
                    string query = @"
                        SELECT 
                            r.ReservationID,
                            r.CustomerName,
                            r.TicketNumber,
                            r.CreatedAt,
                            r.TotalPrice
                        FROM Reservations r
                        WHERE r.Status = 'Done'
                        AND date(r.CreatedAt) <= date('now', '-' || @DaysOld || ' days')
                        ORDER BY r.CreatedAt ASC";

                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@DaysOld", daysOld);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var reservation = new Dictionary<string, object>();
                                for (int i = 0; i < reader.FieldCount; i++)
                                {
                                    reservation[reader.GetName(i)] = reader.GetValue(i);
                                }
                                oldReservations.Add(reservation);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting old done reservations: {ex.Message}");
            }

            return oldReservations;
        }
        // Add these methods to your Database class

        // Save button cooldown setting
        public static void SaveButtonCooldown(int cooldownSeconds)
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SQLiteCommand(
                    @"INSERT OR REPLACE INTO Configuration (ConfigKey, ConfigValue, Description, LastUpdated) 
              VALUES ('ButtonCooldown', @Value, 'Button cooldown in seconds (1-60)', CURRENT_TIMESTAMP)", conn))
                {
                    cmd.Parameters.AddWithValue("@Value", cooldownSeconds.ToString());
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving button cooldown: {ex.Message}");
                throw;
            }
        }

        // Get button cooldown setting
        public static int GetButtonCooldown()
        {
            try
            {
                using (var conn = GetConnection())
                using (var cmd = new SQLiteCommand(
                    "SELECT ConfigValue FROM Configuration WHERE ConfigKey = 'ButtonCooldown'", conn))
                {
                    var result = cmd.ExecuteScalar();
                    if (result != null && result != DBNull.Value && int.TryParse(result.ToString(), out int cooldown))
                    {
                        return Math.Max(1, Math.Min(60, cooldown)); // Ensure 1-60 range
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting button cooldown: {ex.Message}");
            }

            return 3; // Default value
        }
        #endregion
    }
}