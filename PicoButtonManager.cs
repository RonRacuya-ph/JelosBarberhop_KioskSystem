using System;
using System.IO.Ports;
using System.Windows.Forms;
using System.Data.SQLite;

namespace JelosBarbershopSystem
{
    public class PicoButtonManager : IDisposable
    {
        private SerialPort picoSerial;
        private frmQueueDisplay queueDisplay;
        private ucReservations reservationsControl;
        private bool isInitialized = false;

        public event EventHandler<string> ButtonPressed;
        public event EventHandler<string> ConnectionStatusChanged;

        public PicoButtonManager()
        {
            InitializeConnection();
        }

        public void SetQueueDisplay(frmQueueDisplay display)
        {
            queueDisplay = display;
        }

        public void SetReservationsControl(ucReservations reservations)
        {
            reservationsControl = reservations;
        }

        private void InitializeConnection()
        {
            try
            {
                string[] ports = SerialPort.GetPortNames();
                Console.WriteLine($"Available COM ports: {string.Join(", ", ports)}");

                foreach (string port in ports)
                {
                    try
                    {
                        picoSerial = new SerialPort(port, 115200);
                        picoSerial.Open();
                        picoSerial.DataReceived += PicoSerial_DataReceived;
                        isInitialized = true;

                        ConnectionStatusChanged?.Invoke(this, $"Connected to Pico on {port}");
                        Console.WriteLine($"Successfully connected to Pico on {port}");

                        // Send test command
                        SendToPico("STATUS");
                        break;
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Failed to connect to {port}: {ex.Message}");
                    }
                }

                if (!isInitialized)
                {
                    ConnectionStatusChanged?.Invoke(this, "Pico not connected");
                    Console.WriteLine("Pico not found. Using keyboard fallback.");
                }
            }
            catch (Exception ex)
            {
                ConnectionStatusChanged?.Invoke(this, $"Connection error: {ex.Message}");
                Console.WriteLine($"Pico connection error: {ex.Message}");
            }
        }

        private void PicoSerial_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string message = picoSerial.ReadLine()?.Trim();

                if (!string.IsNullOrEmpty(message))
                {
                    Console.WriteLine($"Received from Pico: {message}");

                    // Handle different message formats
                    if (message.StartsWith("CHAIR:"))
                    {
                        // Format: "CHAIR:1"
                        ProcessChairButton(message.Substring(6));
                    }
                    else if (message.Length == 2 && message.StartsWith("B"))
                    {
                        // Format: "B1", "B2", etc.
                        ProcessChairButton(message.Substring(1));
                    }
                    else if (int.TryParse(message, out int chairNumber))
                    {
                        // Format: "1", "2", etc.
                        ProcessChairButton(chairNumber.ToString());
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error reading from Pico: {ex.Message}");
            }
        }

        private void ProcessChairButton(string chairNumberStr)
        {
            if (int.TryParse(chairNumberStr, out int chairNumber) && chairNumber >= 1 && chairNumber <= 8)
            {
                ButtonPressed?.Invoke(this, $"Chair {chairNumber} button pressed");

                // Process on UI thread
                if (Application.OpenForms.Count > 0)
                {
                    Application.OpenForms[0].BeginInvoke(new Action(() =>
                    {
                        ProcessChairAction(chairNumber);
                    }));
                }
            }
        }

        private void ProcessChairAction(int chairNumber)
        {
            Console.WriteLine($"Processing Chair {chairNumber} action...");

            // 1. Update Queue Display (handles DB update internally via ProcessChairButton)
            if (queueDisplay != null && !queueDisplay.IsDisposed)
            {
                // Use wrapper method that matches delegate signature
                if (queueDisplay.InvokeRequired)
                {
                    queueDisplay.Invoke(new Action<int>(queueDisplay.ProcessChairButtonWithCooldown), chairNumber);
                }
                else
                {
                    queueDisplay.ProcessChairButtonWithCooldown(chairNumber);
                }

                // Refresh the queue display
                queueDisplay.ManualRefresh();
            }

            // 2. Refresh Reservations control (DB already updated by ProcessChairButton above)
            if (reservationsControl != null && !reservationsControl.IsDisposed)
            {
                if (reservationsControl.InvokeRequired)
                {
                    reservationsControl.Invoke(new Action(reservationsControl.LoadReservations));
                }
                else
                {
                    reservationsControl.LoadReservations();
                }
            }
        }

        // FIXED: Use Database.GetConnection() instead of hardcoded connection string
        private void UpdateReservationStatus(int chairNumber)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // Debug: Check current status
                    string debugQuery = @"
                        SELECT TicketNumber, Status 
                        FROM Reservations 
                        WHERE ChairID = @chairId 
                        AND Status IN ('Ongoing', 'Waiting')
                        ORDER BY CASE Status 
                            WHEN 'Ongoing' THEN 1 
                            WHEN 'Waiting' THEN 2 
                            ELSE 3 END, 
                            CreatedAt";

                    Console.WriteLine($"=== Before Update - Chair {chairNumber} ===");
                    using (var debugCmd = new SQLiteCommand(debugQuery, conn))
                    {
                        debugCmd.Parameters.AddWithValue("@chairId", chairNumber);
                        using (var reader = debugCmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                Console.WriteLine($"Ticket: {reader["TicketNumber"]}, Status: {reader["Status"]}");
                            }
                        }
                    }

                    // First, check if there's an ongoing service to complete
                    string ongoingQuery = @"
                        SELECT TicketNumber 
                        FROM Reservations 
                        WHERE ChairID = @chairId AND Status = 'Ongoing' 
                        ORDER BY CreatedAt DESC 
                        LIMIT 1";

                    string currentTicket = null;
                    using (var cmd = new SQLiteCommand(ongoingQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@chairId", chairNumber);
                        currentTicket = cmd.ExecuteScalar()?.ToString();
                    }

                    // If there's an ongoing service, mark it as done
                    if (!string.IsNullOrEmpty(currentTicket))
                    {
                        string completeQuery = @"
                            UPDATE Reservations 
                            SET Status = 'Done' 
                            WHERE TicketNumber = @ticket AND ChairID = @chairId";

                        using (var cmd = new SQLiteCommand(completeQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@ticket", currentTicket);
                            cmd.Parameters.AddWithValue("@chairId", chairNumber);
                            int rowsCompleted = cmd.ExecuteNonQuery();

                            if (rowsCompleted > 0)
                            {
                                Console.WriteLine($"Marked ticket {currentTicket} as done for Chair {chairNumber}");
                            }
                        }
                    }

                    // Then, start next waiting service
                    string waitingQuery = @"
                        SELECT TicketNumber 
                        FROM Reservations 
                        WHERE ChairID = @chairId AND Status = 'Waiting' 
                        ORDER BY CreatedAt ASC 
                        LIMIT 1";

                    string nextTicket = null;
                    using (var cmd = new SQLiteCommand(waitingQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@chairId", chairNumber);
                        nextTicket = cmd.ExecuteScalar()?.ToString();
                    }

                    if (!string.IsNullOrEmpty(nextTicket))
                    {
                        string startQuery = @"
                            UPDATE Reservations 
                            SET Status = 'Ongoing' 
                            WHERE TicketNumber = @ticket AND ChairID = @chairId";

                        using (var cmd = new SQLiteCommand(startQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@ticket", nextTicket);
                            cmd.Parameters.AddWithValue("@chairId", chairNumber);
                            int rowsStarted = cmd.ExecuteNonQuery();

                            if (rowsStarted > 0)
                            {
                                Console.WriteLine($"Started ticket {nextTicket} for Chair {chairNumber}");
                            }
                            else
                            {
                                Console.WriteLine($"No waiting customers for Chair {chairNumber}");
                            }
                        }
                    }

                    // Debug: Check after update
                    Console.WriteLine($"=== After Update - Chair {chairNumber} ===");
                    using (var debugCmd = new SQLiteCommand(debugQuery, conn))
                    {
                        debugCmd.Parameters.AddWithValue("@chairId", chairNumber);
                        using (var reader = debugCmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                Console.WriteLine($"Ticket: {reader["TicketNumber"]}, Status: {reader["Status"]}");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error updating reservation status for Chair {chairNumber}: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        public void SendToPico(string message)
        {
            if (isInitialized && picoSerial != null && picoSerial.IsOpen)
            {
                try
                {
                    picoSerial.WriteLine(message);
                    Console.WriteLine($"Sent to Pico: {message}");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error sending to Pico: {ex.Message}");
                }
            }
        }

        public void Dispose()
        {
            if (picoSerial != null)
            {
                try
                {
                    picoSerial.DataReceived -= PicoSerial_DataReceived;
                    picoSerial.Close();
                    picoSerial.Dispose();
                }
                catch { }
            }
        }
    }
}