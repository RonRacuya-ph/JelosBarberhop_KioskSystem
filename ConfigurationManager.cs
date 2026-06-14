using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Linq;

namespace JelosBarbershopSystem
{
    public static class ConfigurationManager
    {
        private static Dictionary<string, string> cache = new Dictionary<string, string>();
        private static bool isInitialized = false;

        // Initialize: Ensure Configuration table exists
        public static void Initialize()
        {
            if (isInitialized) return;

            try
            {
                using (var conn = Database.GetConnection())
                {
                    // Check if Configuration table exists
                    using (var cmd = new SQLiteCommand(
                        "SELECT name FROM sqlite_master WHERE type='table' AND name='Configuration';", conn))
                    {
                        var tableExists = cmd.ExecuteScalar() != null;

                        if (!tableExists)
                        {
                            CreateConfigurationTable(conn);
                        }
                    }
                }

                isInitialized = true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing ConfigurationManager: {ex.Message}");
                throw;
            }
        }

        private static void CreateConfigurationTable(SQLiteConnection conn)
        {
            using (var cmd = new SQLiteCommand(conn))
            {
                cmd.CommandText = @"
                CREATE TABLE Configuration (
                    ConfigID INTEGER PRIMARY KEY AUTOINCREMENT,
                    ConfigKey TEXT UNIQUE NOT NULL,
                    ConfigValue TEXT NOT NULL,
                    Description TEXT,
                    LastUpdated DATETIME DEFAULT CURRENT_TIMESTAMP
                );";
                cmd.ExecuteNonQuery();

                // Insert default values - Queue configs removed
                cmd.CommandText = @"
                INSERT INTO Configuration (ConfigKey, ConfigValue, Description) VALUES
                    ('TicketNumberPrefix', 'YY-', 'Ticket number prefix (YY for year)'),
                    ('TicketNumberStart', '0001', 'Starting ticket number');";
                cmd.ExecuteNonQuery();

                Console.WriteLine("Configuration table created with default values");
            }
        }

        // Get configuration value
        public static string GetConfigValue(string configKey, string defaultValue = "")
        {
            try
            {
                // Ensure initialized
                if (!isInitialized) Initialize();

                // Check cache first
                if (cache.ContainsKey(configKey))
                    return cache[configKey];

                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand(
                        "SELECT ConfigValue FROM Configuration WHERE ConfigKey = @Key", conn))
                    {
                        cmd.Parameters.AddWithValue("@Key", configKey);
                        object result = cmd.ExecuteScalar();

                        string value = result != null ? result.ToString() : defaultValue;

                        // Cache the value
                        cache[configKey] = value;

                        return value;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting config {configKey}: {ex.Message}");
                return defaultValue;
            }
        }

        // Set configuration value
        public static bool SetConfigValue(string configKey, string configValue, string description = "")
        {
            try
            {
                if (!isInitialized) Initialize();

                using (var conn = Database.GetConnection())
                {
                    // Check if config exists
                    bool exists = false;
                    using (var checkCmd = new SQLiteCommand(
                        "SELECT COUNT(*) FROM Configuration WHERE ConfigKey = @Key", conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Key", configKey);
                        long count = (long)checkCmd.ExecuteScalar();
                        exists = count > 0;
                    }

                    if (exists)
                    {
                        // Update existing
                        using (var updateCmd = new SQLiteCommand(
                            "UPDATE Configuration SET ConfigValue = @Value, Description = @Desc, LastUpdated = CURRENT_TIMESTAMP WHERE ConfigKey = @Key", conn))
                        {
                            updateCmd.Parameters.AddWithValue("@Key", configKey);
                            updateCmd.Parameters.AddWithValue("@Value", configValue);
                            updateCmd.Parameters.AddWithValue("@Desc", description);
                            updateCmd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        // Insert new
                        using (var insertCmd = new SQLiteCommand(
                            "INSERT INTO Configuration (ConfigKey, ConfigValue, Description) VALUES (@Key, @Value, @Desc)", conn))
                        {
                            insertCmd.Parameters.AddWithValue("@Key", configKey);
                            insertCmd.Parameters.AddWithValue("@Value", configValue);
                            insertCmd.Parameters.AddWithValue("@Desc", description);
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }

                // Update cache
                cache[configKey] = configValue;

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error setting config {configKey}: {ex.Message}");
                return false;
            }
        }

        // Clear cache
        public static void ClearCache()
        {
            cache.Clear();
        }

        // Get all configurations
        public static List<Dictionary<string, object>> GetAllConfigurations()
        {
            var configs = new List<Dictionary<string, object>>();

            try
            {
                if (!isInitialized) Initialize();

                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand(
                        "SELECT ConfigKey, ConfigValue, Description, LastUpdated FROM Configuration ORDER BY ConfigKey", conn))
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var config = new Dictionary<string, object>
                                {
                                    ["ConfigKey"] = reader["ConfigKey"].ToString(),
                                    ["ConfigValue"] = reader["ConfigValue"].ToString(),
                                    ["Description"] = reader["Description"].ToString(),
                                    ["LastUpdated"] = reader["LastUpdated"].ToString()
                                };
                                configs.Add(config);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting all configs: {ex.Message}");
            }

            return configs;
        }

        // Get ticket number related methods
        public static string GetTicketNumberPrefix()
        {
            return GetConfigValue("TicketNumberPrefix", "YY-");
        }

        public static string GetTicketNumberStart()
        {
            return GetConfigValue("TicketNumberStart", "0001");
        }

        // Generate next ticket number using configuration - IMPROVED VERSION
        public static string GenerateNextTicketNumber()
        {
            try
            {
                string prefix = GetTicketNumberPrefix();

                // Replace YY with current year (last 2 digits)
                string processedPrefix = prefix.Replace("YY", DateTime.Now.ToString("yy"));

                // Get today's date
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                string defaultStart = GetTicketNumberStart();

                // Get the next sequence number
                int nextSequence = GetNextTicketSequence(today, defaultStart, processedPrefix);

                Console.WriteLine($"DEBUG: Generating ticket - Prefix: {processedPrefix}, Date: {today}, NextSequence: {nextSequence:D4}");

                return $"{processedPrefix}{nextSequence:D4}";
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating ticket number: {ex.Message}");
                // Fallback to timestamp-based number
                return "T" + DateTime.Now.ToString("yyMMddHHmmss");
            }
        }

        private static int GetNextTicketSequence(string date, string defaultStart, string currentPrefix)
        {
            using (var conn = Database.GetConnection())
            {
                // Try to get the maximum ticket number for today that matches our prefix
                using (var cmd = new SQLiteCommand(@"
                    SELECT TicketNumber 
                    FROM Reservations 
                    WHERE date(CreatedAt) = @Date
                    AND TicketNumber LIKE @PrefixPattern
                    ORDER BY TicketNumber DESC
                    LIMIT 1
                ", conn))
                {
                    cmd.Parameters.AddWithValue("@Date", date);
                    cmd.Parameters.AddWithValue("@PrefixPattern", currentPrefix + "%");

                    string latestTicket = cmd.ExecuteScalar()?.ToString();
                    Console.WriteLine($"DEBUG: Latest ticket with prefix '{currentPrefix}': {latestTicket}");

                    if (string.IsNullOrEmpty(latestTicket))
                    {
                        // No tickets with this prefix today, start from configured start number
                        int startNum = int.TryParse(defaultStart, out int num) ? num : 1;
                        Console.WriteLine($"DEBUG: No existing tickets, starting from: {startNum}");
                        return startNum;
                    }

                    // Extract the numeric part from the latest ticket
                    string numericPart = latestTicket.Substring(currentPrefix.Length);
                    if (int.TryParse(numericPart, out int latestNum))
                    {
                        // Increment by 1
                        int nextNum = latestNum + 1;

                        // If we exceed 9999, wrap around to the configured start
                        int maxNum = 9999;
                        if (nextNum > maxNum)
                        {
                            // Check for wrap-around - find the lowest available number
                            nextNum = FindNextAvailableTicketNumber(conn, date, currentPrefix, defaultStart);
                        }

                        Console.WriteLine($"DEBUG: Latest number: {latestNum}, Next number: {nextNum}");
                        return nextNum;
                    }
                    else
                    {
                        // Can't parse, start from default
                        int startNum = int.TryParse(defaultStart, out int num) ? num : 1;
                        Console.WriteLine($"DEBUG: Can't parse ticket number, starting from: {startNum}");
                        return startNum;
                    }
                }
            }
        }

        private static int FindNextAvailableTicketNumber(SQLiteConnection conn, string date, string prefix, string defaultStart)
        {
            // Get all ticket numbers for today with this prefix
            List<int> existingNumbers = new List<int>();

            using (var cmd = new SQLiteCommand(@"
                SELECT TicketNumber 
                FROM Reservations 
                WHERE date(CreatedAt) = @Date
                AND TicketNumber LIKE @PrefixPattern
            ", conn))
            {
                cmd.Parameters.AddWithValue("@Date", date);
                cmd.Parameters.AddWithValue("@PrefixPattern", prefix + "%");

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string ticketNumber = reader["TicketNumber"].ToString();
                        if (ticketNumber.StartsWith(prefix))
                        {
                            string numericPart = ticketNumber.Substring(prefix.Length);
                            if (int.TryParse(numericPart, out int num))
                            {
                                existingNumbers.Add(num);
                            }
                        }
                    }
                }
            }

            Console.WriteLine($"DEBUG: Found {existingNumbers.Count} existing ticket numbers");

            // Sort the numbers
            existingNumbers.Sort();

            // Try to find a gap starting from the configured start
            int startNum = int.TryParse(defaultStart, out int start) ? start : 1;

            for (int i = startNum; i <= 9999; i++)
            {
                if (!existingNumbers.Contains(i))
                {
                    Console.WriteLine($"DEBUG: Found available number at gap: {i}");
                    return i;
                }
            }

            // If all numbers 1-9999 are used (very unlikely), start from 1
            Console.WriteLine($"DEBUG: All numbers used, starting from 1");
            return 1;
        }

        // Debug method to check current ticket generation
        public static void DebugTicketSystem()
        {
            try
            {
                string prefix = GetTicketNumberPrefix();
                string currentPrefix = prefix.Replace("YY", DateTime.Now.ToString("yy"));
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                string defaultStart = GetTicketNumberStart();

                Console.WriteLine($"=== TICKET SYSTEM DEBUG ===");
                Console.WriteLine($"Current date: {DateTime.Now}");
                Console.WriteLine($"Prefix from config: {prefix}");
                Console.WriteLine($"Current prefix (YY replaced): {currentPrefix}");
                Console.WriteLine($"Today for query: {today}");
                Console.WriteLine($"Default start: {defaultStart}");

                using (var conn = Database.GetConnection())
                {
                    // Count total reservations today
                    using (var cmd = new SQLiteCommand(
                        "SELECT COUNT(*) FROM Reservations WHERE date(CreatedAt) = @Date", conn))
                    {
                        cmd.Parameters.AddWithValue("@Date", today);
                        int totalToday = Convert.ToInt32(cmd.ExecuteScalar());
                        Console.WriteLine($"Total reservations today: {totalToday}");
                    }

                    // Get all ticket numbers for today
                    using (var cmd = new SQLiteCommand(
                        "SELECT ReservationID, TicketNumber, CreatedAt FROM Reservations WHERE date(CreatedAt) = @Date ORDER BY CreatedAt", conn))
                    {
                        cmd.Parameters.AddWithValue("@Date", today);

                        using (var reader = cmd.ExecuteReader())
                        {
                            Console.WriteLine("Existing tickets today:");
                            int count = 0;
                            while (reader.Read())
                            {
                                count++;
                                int id = Convert.ToInt32(reader["ReservationID"]);
                                string ticket = reader["TicketNumber"].ToString();
                                string createdAt = reader["CreatedAt"].ToString();
                                Console.WriteLine($"  {count}. ID: {id}, Ticket: {ticket}, CreatedAt: {createdAt}");
                            }
                            if (count == 0)
                            {
                                Console.WriteLine("  None");
                            }
                        }
                    }

                    // Test ticket generation
                    Console.WriteLine($"\nTesting ticket generation:");
                    string testTicket1 = GenerateNextTicketNumber();
                    Console.WriteLine($"Test 1: {testTicket1}");

                    // Simulate saving
                    System.Threading.Thread.Sleep(100);

                    string testTicket2 = GenerateNextTicketNumber();
                    Console.WriteLine($"Test 2: {testTicket2}");

                    if (testTicket1 == testTicket2)
                    {
                        Console.WriteLine("WARNING: Same ticket generated twice!");
                    }
                    else
                    {
                        Console.WriteLine("SUCCESS: Different tickets generated");
                    }
                }

                Console.WriteLine($"=== END DEBUG ===\n");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Debug error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }
    }
}