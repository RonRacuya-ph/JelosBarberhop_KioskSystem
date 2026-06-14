using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.IO;

namespace JelosBarbershopSystem
{
    public partial class ucReservations : UserControl
    {
        private Timer printTimer;
        private Timer notificationTimer;
        private bool notificationShown = false;

        public ucReservations()
        {
            InitializeComponent();
            InitializePrintTimer();
            InitializeNotificationTimer();
            WireUpPrintButtonEvent();
            CheckReservationsOnLoad();
        }

        private void ucReservations_Load(object sender, EventArgs e)
        {
            LoadReservations();
        }

        #region Notification System

        private void InitializeNotificationTimer()
        {
            notificationTimer = new Timer();
            notificationTimer.Interval = 60000; // Check every minute
            notificationTimer.Tick += NotificationTimer_Tick;
            notificationTimer.Start();
        }

        private void NotificationTimer_Tick(object sender, EventArgs e)
        {
            CheckDoneReservationsCount();
        }

        private void CheckReservationsOnLoad()
        {
            // Check for 100+ done reservations when control loads
            Task.Delay(2000).ContinueWith(t =>
            {
                CheckDoneReservationsCount();
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void CheckDoneReservationsCount()
        {
            try
            {
                int doneCount = GetDoneReservationsCount();

                if (doneCount >= 100 && !notificationShown)
                {
                    ShowReservationsNotification(doneCount);
                    notificationShown = true;
                }
                else if (doneCount < 100)
                {
                    notificationShown = false; // Reset if count goes below threshold
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking done reservations: {ex.Message}");
            }
        }

        private int GetDoneReservationsCount()
        {
            try
            {
                using (var conn = Database.GetConnection())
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

        private void ShowReservationsNotification(int count)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int>(ShowReservationsNotification), count);
                return;
            }

            string message = $"⚠️ SYSTEM NOTIFICATION ⚠️\n\n";
            message += $"There are {count} 'Done' reservations in the system!\n\n";
            message += $"Accumulating too many reservations can slow down the system.\n";
            message += $"Would you like to export them now to free up space and maintain performance?\n\n";
            message += $"Options:\n";
            message += $"• Yes: Export all done reservations to CSV now\n";
            message += $"• Later: Remind me again in 30 minutes\n";

            DialogResult result = MessageBox.Show(message, "Reservations Alert - System Performance",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button1);

            if (result == DialogResult.Yes)
            {
                ExportDoneReservations();
            }
            else if (result == DialogResult.No)
            {
                // Set timer to remind after 30 minutes
                SetReminderTimer();
            }
        }

        private void SetReminderTimer()
        {
            var reminderTimer = new Timer();
            reminderTimer.Interval = 30 * 60 * 1000; // 30 minutes
            reminderTimer.Tick += (s, e) =>
            {
                reminderTimer.Stop();
                reminderTimer.Dispose();
                notificationShown = false; // Reset to show notification again
                CheckDoneReservationsCount();
            };
            reminderTimer.Start();

            MessageBox.Show("You will be reminded again in 30 minutes.", "Reminder Set",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        #endregion

        #region Export Functionality

        private void ExportDoneReservations()
        {
            try
            {
                var reservations = GetDoneReservationsForExport();

                if (reservations.Count == 0)
                {
                    MessageBox.Show("No 'Done' reservations to export.", "Export",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "CSV Files (*.csv)|*.csv";
                    saveFileDialog.FilterIndex = 1;
                    saveFileDialog.RestoreDirectory = true;
                    saveFileDialog.FileName = $"Reservations_Export_{DateTime.Now:yyyyMMdd_HHmmss}";
                    saveFileDialog.Title = "Export Done Reservations";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        string csvContent = GenerateCSVContent(reservations);
                        File.WriteAllText(saveFileDialog.FileName, csvContent, Encoding.UTF8);

                        MessageBox.Show($"Successfully exported {reservations.Count} 'Done' reservations to:\n{saveFileDialog.FileName}",
                            "Export Successful",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting reservations: {ex.Message}", "Export Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private List<Dictionary<string, object>> GetDoneReservationsForExport()
        {
            var reservations = new List<Dictionary<string, object>>();

            try
            {
                using (var conn = Database.GetConnection())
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
                                reservation["AddOnNames"] = Database.GetAddonNamesOptimized(addonIds);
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

        private string GenerateCSVContent(List<Dictionary<string, object>> reservations)
        {
            StringBuilder csvContent = new StringBuilder();

            // Add headers
            csvContent.AppendLine("Jelo's Barbershop - Reservations Export");
            csvContent.AppendLine($"Export Date: {DateTime.Now:MMMM dd, yyyy hh:mm tt}");
            csvContent.AppendLine($"Total Records: {reservations.Count}");
            csvContent.AppendLine();

            // Define column headers
            var headers = new List<string>
            {
                "ReservationID",
                "CustomerName",
                "ContactNumber",
                "TicketNumber",
                "ChairName",
                "BarberName",
                "ServiceName",
                "AddOnNames",
                "PackageName",
                "TotalPrice",
                "CreatedAt",
                "PreferredDate",
                "Source",
                "Status"
            };

            csvContent.AppendLine(string.Join(",", headers));

            // Add data rows
            foreach (var row in reservations)
            {
                var rowValues = new List<string>();

                foreach (string header in headers)
                {
                    string value = "";
                    if (row.ContainsKey(header))
                    {
                        object cellValue = row[header];
                        value = cellValue?.ToString() ?? "";

                        // Format dates and prices if needed
                        if (header == "CreatedAt" || header == "PreferredDate")
                        {
                            if (DateTime.TryParse(value, out DateTime dateValue))
                            {
                                value = dateValue.ToString("MM/dd/yyyy hh:mm tt");
                            }
                        }
                        else if (header == "TotalPrice")
                        {
                            if (decimal.TryParse(value, out decimal priceValue))
                            {
                                value = priceValue.ToString("0.00");
                            }
                        }
                    }

                    // Escape CSV values
                    if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
                    {
                        value = $"\"{value.Replace("\"", "\"\"")}\"";
                    }
                    rowValues.Add(value);
                }

                csvContent.AppendLine(string.Join(",", rowValues));
            }

            return csvContent.ToString();
        }

        #endregion

        #region Existing Code (Minimal Changes)

        private void WireUpPrintButtonEvent()
        {
            if (btnPrintReprint != null)
            {
                btnPrintReprint.Click += btnPrintReprint_Click;
            }
        }

        private void btnPrintReprint_Click(object sender, EventArgs e)
        {
            if (dgvReservations.CurrentRow == null)
            {
                MessageBox.Show("Please select a reservation to print.", "No Selection",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int reservationId = Convert.ToInt32(dgvReservations.CurrentRow.Cells["ReservationID"].Value);
            var reservationData = GetReservationDataForPrinting(reservationId);

            if (reservationData != null)
            {
                try
                {
                    PrintReservationTicket(reservationData);

                    string source = dgvReservations.CurrentRow.Cells["Source"]?.Value?.ToString() ?? "";
                    bool isPrinted = Convert.ToBoolean(dgvReservations.CurrentRow.Cells["IsPrinted"]?.Value ?? false);

                    if (source == "Walk-in" && !isPrinted)
                    {
                        MarkAsPrinted(reservationId);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Printing error: {ex.Message}", "Print Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private class ReservationPrintData
        {
            public string CustomerName;
            public string ContactNumber;
            public string ServiceName;
            public string ChairName;
            public string PackageName;
            public string Addons;
            public string BarberName;
            public string TicketNumber;
            public DateTime DateTimeNow;
            public decimal ServicePrice;
            public decimal PackagePrice;
            public decimal TotalPrice;
        }

        private ReservationPrintData GetReservationDataForPrinting(int reservationId)
        {
            using (var conn = Database.GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT 
                    r.CustomerName,
                    r.ContactNumber,
                    r.TicketNumber,
                    r.CreatedAt,
                    r.TotalPrice,
                    c.ChairName,
                    COALESCE(c.BarberName, r.BarberName, 'N/A') AS BarberName,
                    s.ServiceName,
                    s.Price AS ServicePrice,
                    p.PackageName,
                    p.Price AS PackagePrice,
                    r.AddOnIDs,
                    r.Source
                FROM Reservations r
                LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                LEFT JOIN Packages p ON r.PackageID = p.PackageID
                WHERE r.ReservationID = @id;
            ", conn))
            {
                cmd.Parameters.AddWithValue("@id", reservationId);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        var data = new ReservationPrintData();

                        data.CustomerName = reader["CustomerName"].ToString();
                        data.ContactNumber = reader["ContactNumber"].ToString();
                        data.TicketNumber = reader["TicketNumber"].ToString();
                        data.DateTimeNow = Convert.ToDateTime(reader["CreatedAt"]);
                        data.ChairName = reader["ChairName"]?.ToString() ?? "N/A";
                        data.BarberName = reader["BarberName"]?.ToString() ?? "N/A";
                        data.ServiceName = reader["ServiceName"]?.ToString() ?? "N/A";
                        data.PackageName = reader["PackageName"]?.ToString() ?? "N/A";

                        string addonIds = reader["AddOnIDs"]?.ToString() ?? "";
                        data.Addons = GetAddonDisplayText(addonIds);

                        data.ServicePrice = reader["ServicePrice"] != DBNull.Value ?
                            Convert.ToDecimal(reader["ServicePrice"]) : 0;
                        data.PackagePrice = reader["PackagePrice"] != DBNull.Value ?
                            Convert.ToDecimal(reader["PackagePrice"]) : 0;
                        data.TotalPrice = reader["TotalPrice"] != DBNull.Value ?
                            Convert.ToDecimal(reader["TotalPrice"]) : 0;

                        return data;
                    }
                }
            }
            return null;
        }

        private string GetAddonDisplayText(string addonIds)
        {
            if (string.IsNullOrEmpty(addonIds) || addonIds == "NULL")
                return "N/A";

            try
            {
                var addonNames = new List<string>();
                using (var conn = Database.GetConnection())
                {
                    var idList = addonIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                        .Select(id => id.Trim())
                                        .Where(id => !string.IsNullOrEmpty(id))
                                        .ToList();

                    if (idList.Count == 0) return "N/A";

                    string placeholders = string.Join(",", idList.Select((_, i) => $"@id{i}"));
                    string sql = $@"
                        SELECT AddOnName 
                        FROM AddOns 
                        WHERE AddOnID IN ({placeholders})
                        ORDER BY AddOnName";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        for (int i = 0; i < idList.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@id{i}", idList[i]);
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                addonNames.Add(reader["AddOnName"].ToString());
                            }
                        }
                    }
                }

                return addonNames.Count > 0 ? string.Join(", ", addonNames) : "N/A";
            }
            catch
            {
                return "N/A";
            }
        }

        private void PrintReservationTicket(ReservationPrintData r)
        {
            try
            {
                string printer = PrinterManager.GetPrinterName();

                if (string.IsNullOrEmpty(printer))
                {
                    MessageBox.Show("No printer configured. Please configure a printer in the admin panel.",
                        "Printer Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!PrinterManager.IsPrinterAvailable(printer))
                {
                    MessageBox.Show($"Printer '{printer}' is not available. Please check printer connection.",
                        "Printer Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Create ONE PrintDocument for both copies
                PrintDocument pd = new PrintDocument();
                pd.PrinterSettings.PrinterName = printer;
                pd.PrinterSettings.Copies = 1;

                int currentCopy = 1;

                pd.PrintPage += (s, e) =>
                {
                    if (currentCopy == 1)
                    {
                        // Print Barber's Copy
                        PrintReservationPage(e, r, 1);
                        currentCopy = 2;
                        e.HasMorePages = true;
                    }
                    else
                    {
                        // Print Customer's Copy
                        PrintReservationPage(e, r, 2);
                        currentCopy = 1;
                        e.HasMorePages = false;
                    }
                };

                pd.Print();
            }
            catch (Exception ex)
            {
                throw new Exception($"Printing error: {ex.Message}", ex);
            }
        }

        private void PrintReservationPage(PrintPageEventArgs e, ReservationPrintData r, int copyNumber = 1)
        {
            // For 57mm paper with 1mm margins
            float paperWidthMM = 57f;
            float marginMM = 1f;
            float usableWidthMM = paperWidthMM - (marginMM * 2);

            // Convert to pixels (203 DPI for thermal printers)
            float dpi = 203f;
            float mmPerInch = 25.4f;

            float marginPixels = marginMM * dpi / mmPerInch;
            float usableWidthPixels = usableWidthMM * dpi / mmPerInch;

            float x = marginPixels;
            float y = marginPixels;

            // Fonts optimized for 57mm paper
            Font fontHeader = new Font("Courier New", 10, FontStyle.Bold);
            Font fontNormal = new Font("Courier New", 8, FontStyle.Regular);
            Font fontBold = new Font("Courier New", 9, FontStyle.Bold);
            Font fontFooter = new Font("Courier New", 8, FontStyle.Bold);

            // Character count for 57mm paper with Courier 8pt
            int maxCharsPerLine = 26;

            // Helper functions
            void Draw(string text, Font font)
            {
                e.Graphics.DrawString(text, font, Brushes.Black, x, y);
                y += font.GetHeight(e.Graphics) + 1;
            }

            void DrawDivider()
            {
                string divider = new string('-', maxCharsPerLine);
                Draw(divider, fontNormal);
            }

            void DrawLabelValue(string label, string value, Font font)
            {
                if (string.IsNullOrEmpty(value) || value == "N/A")
                    return;

                Draw(label, font);

                int indentSpaces = 4;
                int maxValuePerLine = maxCharsPerLine - indentSpaces;

                if (value.Length <= maxValuePerLine)
                {
                    Draw(new string(' ', indentSpaces) + value, font);
                    return;
                }

                string[] words = value.Split(' ');
                string indent = new string(' ', indentSpaces);
                StringBuilder currentLine = new StringBuilder(indent);

                foreach (string word in words)
                {
                    int wordLength = word.Length;
                    int currentLineLength = currentLine.Length - indentSpaces;

                    if (currentLineLength == 0)
                    {
                        currentLine.Append(word);
                    }
                    else if (currentLineLength + 1 + wordLength <= maxValuePerLine)
                    {
                        currentLine.Append(" " + word);
                    }
                    else
                    {
                        Draw(currentLine.ToString(), font);

                        currentLine.Clear();
                        currentLine.Append(indent);

                        if (wordLength > maxValuePerLine)
                        {
                            string remainingWord = word;
                            while (remainingWord.Length > 0)
                            {
                                int takeLength = Math.Min(maxValuePerLine, remainingWord.Length);
                                string segment = remainingWord.Substring(0, takeLength);

                                int lastDash = segment.LastIndexOf('-');
                                int lastSlash = segment.LastIndexOf('/');
                                int lastSpace = segment.LastIndexOf(' ');
                                int bestBreak = Math.Max(lastDash, Math.Max(lastSlash, lastSpace));

                                if (takeLength < remainingWord.Length && bestBreak > 0 && bestBreak > takeLength / 2)
                                {
                                    takeLength = bestBreak + 1;
                                    segment = remainingWord.Substring(0, takeLength);
                                }

                                Draw(indent + segment, font);
                                remainingWord = remainingWord.Substring(takeLength);

                                currentLine.Clear();
                                currentLine.Append(indent);
                            }
                            continue;
                        }

                        currentLine.Append(word);
                    }
                }

                if (currentLine.Length > indentSpaces)
                {
                    Draw(currentLine.ToString(), font);
                }
            }

            void DrawCommaSeparatedAddons(string label, string value, Font font)
            {
                if (string.IsNullOrEmpty(value) || value == "N/A")
                    return;

                Draw(label, font);

                string[] items = value.Split(',')
                                     .Select(item => item.Trim())
                                     .Where(item => !string.IsNullOrEmpty(item))
                                     .ToArray();

                if (items.Length == 0)
                    return;

                int indentSpaces = 4;
                string indent = new string(' ', indentSpaces);
                int maxValuePerLine = maxCharsPerLine - indentSpaces;

                foreach (string item in items)
                {
                    if (item.Length <= maxValuePerLine)
                    {
                        Draw(indent + item, font);
                    }
                    else
                    {
                        string[] words = item.Split(' ');
                        StringBuilder currentLine = new StringBuilder(indent);

                        foreach (string word in words)
                        {
                            int wordLength = word.Length;
                            int currentLineLength = currentLine.Length - indentSpaces;

                            if (currentLineLength == 0)
                            {
                                currentLine.Append(word);
                            }
                            else if (currentLineLength + 1 + wordLength <= maxValuePerLine)
                            {
                                currentLine.Append(" " + word);
                            }
                            else
                            {
                                Draw(currentLine.ToString(), font);

                                currentLine.Clear();
                                currentLine.Append(indent);

                                if (wordLength > maxValuePerLine)
                                {
                                    string remainingWord = word;
                                    while (remainingWord.Length > 0)
                                    {
                                        int takeLength = Math.Min(maxValuePerLine, remainingWord.Length);
                                        Draw(indent + remainingWord.Substring(0, takeLength), font);
                                        remainingWord = remainingWord.Substring(takeLength);
                                    }
                                    currentLine.Clear();
                                }
                                else
                                {
                                    currentLine.Append(word);
                                }
                            }
                        }

                        if (currentLine.Length > indentSpaces)
                        {
                            Draw(currentLine.ToString(), font);
                        }
                    }
                }
            }

            string TruncateToFit(string text, int maxLength)
            {
                if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                    return text;
                return text.Substring(0, maxLength - 3) + "...";
            }

            // Start printing
            string copyType = copyNumber == 1 ? "BARBER COPY" : "CUSTOMER COPY";

            Draw("JELO'S BARBERSHOP", fontHeader);
            DrawDivider();

            Draw($"Ticket No: {r.TicketNumber}", fontNormal);
            DrawDivider();

            int maxNameLength = maxCharsPerLine - 11;
            Draw($"Name    : {TruncateToFit(r.CustomerName, maxNameLength)}", fontNormal);
            Draw($"Contact : {TruncateToFit(r.ContactNumber, maxNameLength)}", fontNormal);
            Draw($"Chair   : {TruncateToFit(r.ChairName, maxNameLength)}", fontNormal);
            Draw($"Staff   : {TruncateToFit(r.BarberName, maxNameLength)}", fontNormal);

            if (!string.IsNullOrEmpty(r.ServiceName) && r.ServiceName != "N/A")
            {
                DrawLabelValue("Service :", r.ServiceName, fontNormal);
            }

            if (!string.IsNullOrEmpty(r.Addons) && r.Addons != "N/A")
            {
                if (r.Addons.Contains(","))
                {
                    DrawCommaSeparatedAddons("Addons  :", r.Addons, fontNormal);
                }
                else
                {
                    DrawLabelValue("Addons  :", r.Addons, fontNormal);
                }
            }

            if (!string.IsNullOrEmpty(r.PackageName) && r.PackageName != "N/A")
            {
                DrawLabelValue("Package :", r.PackageName, fontNormal);
            }

            DrawDivider();

            decimal addonTotal = 0;
            if (!string.IsNullOrEmpty(r.Addons) && r.Addons != "N/A")
            {
                string addonIds = GetAddonIdsFromNames(r.Addons);
                if (!string.IsNullOrEmpty(addonIds))
                {
                    addonTotal = Database.GetAddonsPrice(addonIds);
                }
            }

            decimal total = r.TotalPrice > 0 ? r.TotalPrice : (r.ServicePrice + r.PackagePrice + addonTotal);

            if (r.ServicePrice > 0)
                Draw($"Service : ₱{r.ServicePrice:F2}", fontNormal);
            if (r.PackagePrice > 0)
                Draw($"Package : ₱{r.PackagePrice:F2}", fontNormal);
            if (addonTotal > 0)
                Draw($"Addons  : ₱{addonTotal:F2}", fontNormal);

            DrawDivider();

            Draw($"Total    : ₱{total:F2}", fontBold);
            y += 2;

            DrawDivider();

            Draw($"Date : {r.DateTimeNow:MM/dd/yyyy}", fontNormal);
            Draw($"Time : {r.DateTimeNow:hh:mm tt}", fontNormal);
            y += 5;

            Draw(copyType, fontBold);

            if (copyNumber == 2)
            {
                y += 10;
                DrawDivider();
                Draw("Give ticket to cashier", fontBold);
                Draw("after service", fontBold);
                y += 5;
                Draw("Thank you", fontFooter);
                Draw("See you again", fontFooter);
            }

            e.HasMorePages = copyNumber == 1;
        }

        private string GetAddonIdsFromNames(string addonNames)
        {
            if (string.IsNullOrEmpty(addonNames) || addonNames == "N/A")
                return "";

            try
            {
                var ids = new List<string>();
                var addonArray = addonNames.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                          .Select(a => a.Trim())
                                          .Where(a => !string.IsNullOrEmpty(a))
                                          .ToList();

                if (addonArray.Count == 0) return "";

                using (var conn = Database.GetConnection())
                {
                    var parameters = addonArray.Select((name, index) => $"@name{index}").ToList();
                    string sql = $@"
                SELECT AddOnID 
                FROM AddOns 
                WHERE AddOnName IN ({string.Join(",", parameters)})";

                    using (var cmd = new SQLiteCommand(sql, conn))
                    {
                        for (int i = 0; i < addonArray.Count; i++)
                        {
                            cmd.Parameters.AddWithValue($"@name{i}", addonArray[i]);
                        }

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                ids.Add(reader["AddOnID"].ToString());
                            }
                        }
                    }
                }

                return string.Join(",", ids);
            }
            catch
            {
                return "";
            }
        }

        private void InitializePrintTimer()
        {
            printTimer = new Timer();
            printTimer.Interval = 2000;
            printTimer.Tick += PrintTimer_Tick;
            printTimer.Start();
        }

        private void PrintTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                var unprinted = GetUnprintedWalkins();
                foreach (var res in unprinted)
                {
                    PrintWalkInTicket(res);
                    MarkAsPrinted(res["ReservationID"]);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Printing error: " + ex.Message);
            }
        }

        private List<Dictionary<string, object>> GetUnprintedWalkins()
        {
            var list = new List<Dictionary<string, object>>();
            using (var conn = Database.GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT 
                    r.ReservationID, 
                    r.CustomerName, 
                    r.ContactNumber, 
                    r.ServiceID,
                    s.ServiceName,
                    s.Price AS ServicePrice,
                    r.AddOnIDs,
                    (SELECT SUM(Price) FROM AddOns WHERE ',' || r.AddOnIDs || ',' LIKE '%,' || AddOnID || ',%') AS AddOnTotal,
                    c.ChairName, 
                    r.TicketNumber,
                    COALESCE(c.BarberName, r.BarberName, '-') AS BarberName, 
                    p.PackageName,
                    p.Price AS PackagePrice,
                    r.TotalPrice,
                    r.CreatedAt,
                    r.IsPrinted
                FROM Reservations r
                LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                LEFT JOIN Packages p ON r.PackageID = p.PackageID
                WHERE r.Source='Walk-in' AND r.IsPrinted=0
                ORDER BY r.CreatedAt ASC;
            ", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    var item = new Dictionary<string, object>();
                    for (int i = 0; i < reader.FieldCount; i++)
                        item[reader.GetName(i)] = reader.GetValue(i);

                    string serviceName = item.ContainsKey("ServiceName") ? item["ServiceName"]?.ToString() : "-";
                    item["ServiceName"] = string.IsNullOrEmpty(serviceName) || serviceName == "NULL" ? "-" : serviceName;

                    decimal servicePrice = item.ContainsKey("ServicePrice") && item["ServicePrice"] != DBNull.Value ?
                        Convert.ToDecimal(item["ServicePrice"]) : 0;
                    item["ServiceTotal"] = servicePrice;

                    string addonIds = item.ContainsKey("AddOnIDs") ? item["AddOnIDs"]?.ToString() : "";
                    if (!string.IsNullOrEmpty(addonIds) && addonIds != "NULL")
                    {
                        item["AddOnNames"] = GetAddonNamesForPrint(addonIds, conn);
                    }
                    else
                    {
                        item["AddOnNames"] = "-";
                    }

                    list.Add(item);
                }
            }
            return list;
        }

        private string GetAddonNamesForPrint(string addonIds, SQLiteConnection conn)
        {
            if (string.IsNullOrEmpty(addonIds) || addonIds == "NULL")
                return "-";

            try
            {
                var idList = addonIds.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                    .Select(id => id.Trim())
                                    .Where(id => !string.IsNullOrEmpty(id))
                                    .ToList();

                if (idList.Count == 0) return "-";

                string placeholders = string.Join(",", idList.Select((_, i) => $"@id{i}"));
                string sql = $@"
                    SELECT GROUP_CONCAT(AddOnName, '\n')
                    FROM AddOns 
                    WHERE AddOnID IN ({placeholders})";

                using (var cmd = new SQLiteCommand(sql, conn))
                {
                    for (int i = 0; i < idList.Count; i++)
                    {
                        cmd.Parameters.AddWithValue($"@id{i}", idList[i]);
                    }

                    object result = cmd.ExecuteScalar();
                    string names = result?.ToString() ?? "-";

                    return FormatWithLineBreaks(names);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting addon names for print: {ex.Message}");
                return "-";
            }
        }

        private string FormatWithLineBreaks(string input)
        {
            if (string.IsNullOrEmpty(input) || input == "-")
                return input;

            var items = input.Split(new[] { ',', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                            .Select(item => item.Trim())
                            .Where(item => !string.IsNullOrEmpty(item))
                            .ToList();

            return string.Join("\n", items);
        }

        private void MarkAsPrinted(object reservationId)
        {
            using (var conn = Database.GetConnection())
            using (var cmd = new SQLiteCommand("UPDATE Reservations SET IsPrinted=1 WHERE ReservationID=@id", conn))
            {
                cmd.Parameters.AddWithValue("@id", reservationId);
                cmd.ExecuteNonQuery();
            }

            LoadReservations();
        }

        private void PrintWalkInTicket(Dictionary<string, object> res)
        {
            try
            {
                string printer = PrinterManager.GetPrinterName();

                if (string.IsNullOrEmpty(printer))
                {
                    MessageBox.Show("No printer configured. Please configure a printer in the admin panel.",
                        "Printer Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!PrinterManager.IsPrinterAvailable(printer))
                {
                    MessageBox.Show($"Printer '{printer}' is not available. Please check printer connection.",
                        "Printer Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                PrintDocument pd = new PrintDocument();
                pd.PrinterSettings.PrinterName = printer;
                pd.PrinterSettings.Copies = 1;

                int currentCopy = 1;

                pd.PrintPage += (s, e) =>
                {
                    if (currentCopy == 1)
                    {
                        PrintWalkInPage(e, res, 1);
                        currentCopy = 2;
                        e.HasMorePages = true;
                    }
                    else
                    {
                        PrintWalkInPage(e, res, 2);
                        currentCopy = 1;
                        e.HasMorePages = false;
                    }
                };

                pd.Print();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Printing error: " + ex.Message);
            }
        }

        private void PrintWalkInPage(PrintPageEventArgs e, Dictionary<string, object> res, int copyNumber = 1)
        {
            float paperWidthMM = 57f;
            float marginMM = 1f;
            float usableWidthMM = paperWidthMM - (marginMM * 2);
            float dpi = 203f;
            float mmPerInch = 25.4f;

            float marginPixels = marginMM * dpi / mmPerInch;
            float usableWidthPixels = usableWidthMM * dpi / mmPerInch;

            float x = marginPixels;
            float y = marginPixels;

            Font fontHeader = new Font("Courier New", 10, FontStyle.Bold);
            Font fontNormal = new Font("Courier New", 8, FontStyle.Regular);
            Font fontBold = new Font("Courier New", 9, FontStyle.Bold);
            Font fontFooter = new Font("Courier New", 8, FontStyle.Bold);

            int maxCharsPerLine = 32;

            void Draw(string text, Font font)
            {
                e.Graphics.DrawString(text, font, Brushes.Black, x, y);
                y += font.GetHeight(e.Graphics) + 1;
            }

            void DrawDivider()
            {
                string divider = new string('-', maxCharsPerLine);
                Draw(divider, fontNormal);
            }

            void DrawLabelValue(string label, string value, Font font)
            {
                if (string.IsNullOrEmpty(value) || value == "N/A" || value == "-")
                    return;

                Draw(label, font);

                int indentSpaces = 4;
                int maxValuePerLine = maxCharsPerLine - indentSpaces;

                if (value.Length <= maxValuePerLine)
                {
                    Draw(new string(' ', indentSpaces) + value, font);
                    return;
                }

                string remainingValue = value;
                string indent = new string(' ', indentSpaces);

                while (!string.IsNullOrEmpty(remainingValue))
                {
                    int charsToTake = Math.Min(maxValuePerLine, remainingValue.Length);
                    string line = indent + remainingValue.Substring(0, charsToTake);
                    Draw(line, font);
                    remainingValue = remainingValue.Substring(charsToTake);
                }
            }

            void DrawCommaSeparatedAddons(string label, string value, Font font)
            {
                if (string.IsNullOrEmpty(value) || value == "N/A" || value == "-")
                    return;

                Draw(label, font);

                string[] items = value.Split(',')
                                     .Select(item => item.Trim())
                                     .Where(item => !string.IsNullOrEmpty(item))
                                     .ToArray();

                if (items.Length == 0)
                    return;

                int indentSpaces = 4;
                string indent = new string(' ', indentSpaces);

                foreach (string item in items)
                {
                    Draw(indent + item, font);
                }
            }

            string TruncateToFit(string text, int maxLength)
            {
                if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
                    return text;
                return text.Substring(0, maxLength - 3) + "...";
            }

            // Extract data
            string ticketNumber = res["TicketNumber"]?.ToString() ?? "";
            string customerName = res["CustomerName"]?.ToString() ?? "";
            string contactNumber = res["ContactNumber"]?.ToString() ?? "";
            string chairName = res["ChairName"]?.ToString() ?? "";
            string barberName = res["BarberName"]?.ToString() ?? "";
            string serviceName = res.ContainsKey("ServiceName") ? res["ServiceName"]?.ToString() : "-";
            string packageName = res["PackageName"]?.ToString() ?? "-";
            string addonNames = res.ContainsKey("AddOnNames") ? res["AddOnNames"]?.ToString() : "-";

            decimal servicePrice = res.ContainsKey("ServiceTotal") && res["ServiceTotal"] != DBNull.Value ?
                Convert.ToDecimal(res["ServiceTotal"]) : 0;
            decimal packagePrice = res.ContainsKey("PackagePrice") && res["PackagePrice"] != DBNull.Value ?
                Convert.ToDecimal(res["PackagePrice"]) : 0;
            decimal addonTotal = res.ContainsKey("AddOnTotal") && res["AddOnTotal"] != DBNull.Value ?
                Convert.ToDecimal(res["AddOnTotal"]) : 0;

            DateTime dateCreated = DateTime.Now;
            if (res.ContainsKey("CreatedAt") && res["CreatedAt"] != DBNull.Value)
            {
                DateTime.TryParse(res["CreatedAt"].ToString(), out dateCreated);
            }

            decimal total = servicePrice + packagePrice + addonTotal;

            // BARBER'S COPY
            Draw("JELO'S BARBERSHOP", fontHeader);
            DrawDivider();

            Draw($"Ticket No: {ticketNumber}", fontNormal);
            DrawDivider();

            int maxNameLength = maxCharsPerLine - 11;
            Draw($"Name    : {TruncateToFit(customerName, maxNameLength)}", fontNormal);
            Draw($"Contact : {TruncateToFit(contactNumber, maxNameLength)}", fontNormal);

            if (!string.IsNullOrEmpty(chairName) && chairName != "-" && chairName != "None")
                Draw($"Chair   : {TruncateToFit(chairName, maxNameLength)}", fontNormal);

            if (!string.IsNullOrEmpty(barberName) && barberName != "-" && barberName != "None")
                Draw($"Staff   : {TruncateToFit(barberName, maxNameLength)}", fontNormal);

            if (serviceName != "-" && serviceName != "None" && !string.IsNullOrEmpty(serviceName))
            {
                DrawLabelValue("Service :", serviceName, fontNormal);
            }

            if (addonNames != "-" && addonNames != "None" && !string.IsNullOrEmpty(addonNames))
            {
                if (addonNames.Contains(","))
                {
                    DrawCommaSeparatedAddons("Addons  :", addonNames, fontNormal);
                }
                else
                {
                    DrawLabelValue("Addons  :", addonNames, fontNormal);
                }
            }

            if (packageName != "-" && packageName != "None" && !string.IsNullOrEmpty(packageName))
            {
                DrawLabelValue("Package :", packageName, fontNormal);
            }

            DrawDivider();

            if (servicePrice > 0)
                Draw($"Service : ₱{servicePrice:F2}", fontNormal);
            if (packagePrice > 0)
                Draw($"Package : ₱{packagePrice:F2}", fontNormal);
            if (addonTotal > 0)
                Draw($"Addons  : ₱{addonTotal:F2}", fontNormal);

            DrawDivider();

            Draw($"Total    : ₱{total:F2}", fontBold);
            y += 2;

            DrawDivider();

            Draw($"Date : {dateCreated:MM/dd/yyyy}", fontNormal);
            Draw($"Time : {dateCreated:hh:mm tt}", fontNormal);
            y += 5;

            string copyType = copyNumber == 1 ? "BARBER COPY" : "CUSTOMER COPY";
            Draw(copyType, fontBold);

            if (copyNumber == 1)
            {
                e.HasMorePages = true;
            }
            else
            {
                y += 10;
                DrawDivider();
                Draw("Give ticket to cashier", fontBold);
                Draw("after service", fontBold);
                y += 5;
                Draw("Thank you", fontFooter);
                Draw("See you again", fontFooter);

                e.HasMorePages = false;
            }
        }

        public void LoadReservations()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    string query = @"
                        SELECT 
                            r.ReservationID,
                            r.CustomerName,
                            r.ContactNumber,
                            r.ServiceID,
                            s.ServiceName,
                            r.AddOnIDs,
                            COALESCE(p.PackageName, '-') AS PackageName,
                            COALESCE(c.ChairName, '-') AS ChairName,
                            COALESCE(c.BarberName, r.BarberName, '-') AS BarberName,
                            r.TicketNumber,
                            r.Source,
                            r.CreatedAt,
                            r.PreferredDate,
                            r.IsPrinted,
                            r.Status,
                            r.TotalPrice
                        FROM Reservations r
                        LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                        LEFT JOIN Packages p ON r.PackageID = p.PackageID
                        LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                        ORDER BY r.CreatedAt DESC;
                    ";

                    using (var da = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        dt.Columns.Add("AddOnNames", typeof(string));

                        foreach (DataRow row in dt.Rows)
                        {
                            string serviceName = row["ServiceName"]?.ToString();
                            if (string.IsNullOrEmpty(serviceName) || serviceName == "NULL")
                            {
                                row["ServiceName"] = "-";
                            }

                            string addonIds = row["AddOnIDs"]?.ToString();
                            if (!string.IsNullOrEmpty(addonIds) && addonIds != "NULL")
                            {
                                row["AddOnNames"] = Database.GetAddonNamesOptimized(addonIds);
                            }
                            else
                            {
                                row["AddOnNames"] = "-";
                            }
                        }

                        dgvReservations.DataSource = dt;
                    }
                }

                ConfigureDataGridViewColumns();
                dgvReservations.ClearSelection();

                if (dgvReservations.Rows.Count > 0)
                    dgvReservations.FirstDisplayedScrollingRowIndex = 0;

                // Check for 100+ done reservations when loading
                CheckDoneReservationsCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading reservations: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridViewColumns()
        {
            dgvReservations.DefaultCellStyle.BackColor = Color.White;
            dgvReservations.DefaultCellStyle.ForeColor = Color.Black;
            dgvReservations.DefaultCellStyle.Font = new Font("Segoe UI", 8);
            dgvReservations.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            dgvReservations.AlternatingRowsDefaultCellStyle.ForeColor = Color.Black;

            dgvReservations.GridColor = Color.Black;
            dgvReservations.CellBorderStyle = DataGridViewCellBorderStyle.SingleVertical;
            dgvReservations.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgvReservations.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            dgvReservations.ColumnHeadersDefaultCellStyle.BackColor = Color.DarkRed;
            dgvReservations.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvReservations.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            dgvReservations.EnableHeadersVisualStyles = false;

            int availableWidth = dgvReservations.Width - 40;

            var columnConfigs = new Dictionary<string, (int width, string header, int displayIndex)>
            {
                {"CustomerName", (availableWidth * 12 / 100, "Customer Name", 0)},
                {"ContactNumber", (availableWidth * 10 / 100, "Contact No.", 1)},
                {"TicketNumber", (availableWidth * 8 / 100, "Ticket No", 2)},
                {"BarberName", (availableWidth * 8 / 100, "Barber", 3)},
                {"CreatedAt", (availableWidth * 10 / 100, "Date", 4)},
                {"ServiceName", (availableWidth * 15 / 100, "Service", 5)},
                {"AddOnNames", (availableWidth * 15 / 100, "Add-ons", 6)},
                {"PackageName", (availableWidth * 10 / 100, "Package", 7)},
                {"TotalPrice", (availableWidth * 10 / 100, "Total Price", 8)},
                {"Status", (availableWidth * 8 / 100, "Status", 9)}
            };

            foreach (var config in columnConfigs)
            {
                string colName = config.Key;

                if (dgvReservations.Columns.Contains(colName))
                {
                    var column = dgvReservations.Columns[colName];
                    column.Visible = true;
                    column.HeaderText = config.Value.header;
                    column.DisplayIndex = config.Value.displayIndex;
                    column.Width = config.Value.width;

                    column.DefaultCellStyle.BackColor = Color.White;
                    column.DefaultCellStyle.ForeColor = Color.Black;
                    column.DefaultCellStyle.Font = new Font("Segoe UI", 8);
                    column.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 200, 200);
                    column.DefaultCellStyle.SelectionForeColor = Color.Black;

                    if (colName == "CreatedAt")
                    {
                        column.DefaultCellStyle.Format = "MM/dd/yyyy HH:mm";
                    }
                    else if (colName == "TotalPrice")
                    {
                        column.DefaultCellStyle.Format = "₱#,##0.00";
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    }
                    else if (colName == "AddOnNames")
                    {
                        column.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.TopLeft;
                    }
                }
            }

            if (dgvReservations.Columns.Contains("Status"))
            {
                var statusCol = dgvReservations.Columns["Status"];
                statusCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                statusCol.DefaultCellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);

                dgvReservations.CellFormatting += (s, e) =>
                {
                    if (e.ColumnIndex == statusCol.Index && e.Value != null)
                    {
                        string status = e.Value.ToString().ToUpper();
                        Color textColor = Color.Black;

                        switch (status)
                        {
                            case "DONE":
                                textColor = Color.DarkGreen;
                                e.CellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
                                e.Value = "✓ DONE";
                                break;
                            case "WAITING":
                                textColor = Color.DarkOrange;
                                e.CellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
                                e.Value = "⏳ WAITING";
                                break;
                            case "ONGOING":
                                textColor = Color.DarkBlue;
                                e.CellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
                                e.Value = "▶ ONGOING";
                                break;
                            case "CANCELLED":
                                textColor = Color.DarkRed;
                                e.CellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
                                e.Value = "✗ CANCELLED";
                                break;
                            default:
                                e.CellStyle.Font = new Font("Segoe UI", 8);
                                e.Value = status;
                                break;
                        }

                        e.CellStyle.BackColor = Color.White;
                        e.CellStyle.ForeColor = textColor;
                    }
                };
            }

            string[] columnsToHide = {
                "PreferredDate", "IsPrinted", "Source",
                "ReservationID", "ServiceID", "AddOnIDs", "ChairName"
            };

            foreach (string colName in columnsToHide)
            {
                if (dgvReservations.Columns.Contains(colName))
                {
                    dgvReservations.Columns[colName].Visible = false;
                }
            }

            dgvReservations.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
            dgvReservations.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvReservations.RowTemplate.Height = 35;
            dgvReservations.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            LoadReservations();
        }

        private void btnDone_Click(object sender, EventArgs e)
        {
            if (dgvReservations.CurrentRow == null)
            {
                MessageBox.Show("Select a reservation to mark as done.", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvReservations.CurrentRow.Cells["ReservationID"].Value);

            try
            {
                using (var conn = Database.GetConnection())
                using (var cmd = new SQLiteCommand("UPDATE Reservations SET Status='Done' WHERE ReservationID=@id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                LoadReservations();

                // Check if we reached 100 after marking as done
                CheckDoneReservationsCount();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error marking as done: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (dgvReservations.CurrentRow == null)
            {
                MessageBox.Show("Select a reservation to cancel.", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvReservations.CurrentRow.Cells["ReservationID"].Value);

            try
            {
                using (var conn = Database.GetConnection())
                using (var cmd = new SQLiteCommand("UPDATE Reservations SET Status='Cancelled' WHERE ReservationID=@id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                LoadReservations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error cancelling reservation: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvReservations.ClearSelection();
            if (dgvReservations.Rows.Count > 0)
                dgvReservations.FirstDisplayedScrollingRowIndex = 0;
        }

        private void btnSync_Click(object sender, EventArgs e)
        {
            MessageBox.Show("Online sync feature coming soon (Phase 2).", "Sync Online",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void pnlButtons_Paint(object sender, PaintEventArgs e)
        {
            // Empty implementation
        }

        private void btnWaiting_Click(object sender, EventArgs e)
        {
            if (dgvReservations.CurrentRow == null)
            {
                MessageBox.Show("Select a reservation to mark as waiting.", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvReservations.CurrentRow.Cells["ReservationID"].Value);

            try
            {
                using (var conn = Database.GetConnection())
                using (var cmd = new SQLiteCommand("UPDATE Reservations SET Status='Waiting' WHERE ReservationID=@id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                LoadReservations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error marking as waiting: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnOngoing_Click(object sender, EventArgs e)
        {
            if (dgvReservations.CurrentRow == null)
            {
                MessageBox.Show("Select a reservation to mark as ongoing.", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvReservations.CurrentRow.Cells["ReservationID"].Value);

            try
            {
                using (var conn = Database.GetConnection())
                using (var cmd = new SQLiteCommand("UPDATE Reservations SET Status='Ongoing' WHERE ReservationID=@id", conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                LoadReservations();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error marking as ongoing: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvReservations.CurrentRow == null)
            {
                MessageBox.Show("Select a reservation to delete.", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvReservations.CurrentRow.Cells["ReservationID"].Value);

            var confirm = MessageBox.Show("Are you sure you want to delete this reservation?",
                                          "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    using (var cmd = new SQLiteCommand("DELETE FROM Reservations WHERE ReservationID=@id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }

                    LoadReservations();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error deleting reservation: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void dgvReservations_SelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection = dgvReservations.CurrentRow != null;
            btnDone.Enabled = hasSelection;
            btnCancel.Enabled = hasSelection;
            btnWaiting.Enabled = hasSelection;
            btnOngoing.Enabled = hasSelection;
            btnDelete.Enabled = hasSelection;
            btnPrintReprint.Enabled = hasSelection;
        }

        #endregion
    }
}