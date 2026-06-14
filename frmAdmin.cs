using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class frmAdmin : Form
    {
        private frmKiosk kioskForm;
        private frmLogin _loginForm;
        private ucReservations reservationsControl;
        private frmQueueDisplay queueDisplayForm;
        private bool kioskVisible = false;
        private bool queueVisible = false;

        public frmAdmin(frmLogin loginForm, frmKiosk kioskForm, ucReservations reservationsControl)
        {
            InitializeComponent();
            _loginForm = loginForm;
            this.kioskForm = kioskForm;
            this.reservationsControl = reservationsControl;

            InitializeDisplayForms();
            RegisterAdminHotkeys();
            AddPrinterButton();
            AddTicketConfigButton();
        }

        public frmAdmin(frmLogin loginForm, ucReservations reservationsControl)
        {
            InitializeComponent();
            _loginForm = loginForm;
            this.reservationsControl = reservationsControl;

            // Create kiosk form with the required reservations parameter
            this.kioskForm = new frmKiosk(reservationsControl);

            InitializeDisplayForms();
            RegisterAdminHotkeys();
            AddPrinterButton();
            AddTicketConfigButton();
        }

        private void InitializeDisplayForms()
        {
            if (kioskForm != null)
            {
                kioskForm.FormClosed += KioskForm_FormClosed;
                PositionFormOnMonitor(kioskForm, 1);
                kioskForm.Hide();
            }

            queueDisplayForm = new frmQueueDisplay();
            queueDisplayForm.FormClosed += QueueForm_FormClosed;
            PositionFormOnMonitor(queueDisplayForm, 2);
            queueDisplayForm.Hide();
        }

        private void KioskForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            kioskVisible = false;
            kioskForm = null;
            UpdateKioskButtonState();
        }

        private void QueueForm_FormClosed(object sender, FormClosedEventArgs e)
        {
            queueVisible = false;
            queueDisplayForm = null;
            UpdateQueueButtonState();
        }

        private void RegisterAdminHotkeys()
        {
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift1", () => SafeButtonClick(btnServices));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift2", () => SafeButtonClick(btnPackages));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift3", () => SafeButtonClick(btnAddons));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift4", () => SafeButtonClick(btnBarbers));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift5", () => SafeButtonClick(btnChairs));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift6", () => SafeButtonClick(btnReservations));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift7", () => SafeButtonClick(btnReports));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift8", () => SafeButtonClick(btnSettings));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift9", () => RefreshCurrentView());
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlShift0", () => SafeButtonClick(btnLogout));
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlK", () => btnShowKiosk.PerformClick());
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlQ", () => btnShowQueue.PerformClick());
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlP", () => ShowPrinterConfig());
            HotkeyManager.RegisterHotkey("frmAdmin", "CtrlT", () => ShowTicketConfig());
        }

        private void SafeButtonClick(Button button)
        {
            if (button != null && button.Enabled)
            {
                button.PerformClick();
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            HotkeyManager.ProcessHotkey(this, e);
        }

        private void RefreshCurrentView()
        {
            if (pnlMain.InvokeRequired)
            {
                pnlMain.Invoke(new Action(RefreshCurrentView));
                return;
            }

            var currentControl = pnlMain.Controls.Count > 0 ? pnlMain.Controls[0] : null;

            if (currentControl is ucReservations reservations)
            {
                reservations.LoadReservations();
            }
            else if (currentControl is ucServices services)
            {
                services.GetType().GetMethod("LoadServices")?.Invoke(services, null);
            }
            else if (currentControl is ucBarbers barbers)
            {
                barbers.GetType().GetMethod("LoadBarbers")?.Invoke(barbers, null);
            }
            else if (currentControl is ucPackages packages)
            {
                packages.GetType().GetMethod("LoadPackages")?.Invoke(packages, null);
            }
            else if (currentControl is ucAddOns addons)
            {
                addons.GetType().GetMethod("LoadAddOns")?.Invoke(addons, null);
            }
            else if (currentControl is ucChairs chairs)
            {
                chairs.GetType().GetMethod("LoadChairs")?.Invoke(chairs, null);
            }
            else if (currentControl is ucReports reports)
            {
                reports.GetType().GetMethod("LoadReports")?.Invoke(reports, null);
            }
            else if (currentControl is ucSettings settings)
            {
                settings.GetType().GetMethod("LoadSettings")?.Invoke(settings, null);
            }
            else if (currentControl is ucPrinterConfig printerConfig)
            {
                printerConfig.GetType().GetMethod("LoadPrinterSettings")?.Invoke(printerConfig, null);
            }
            else if (currentControl is ucTicketConfig ticketConfig)
            {
                ticketConfig.GetType().GetMethod("LoadConfiguration")?.Invoke(ticketConfig, null);
            }
        }

        private void frmAdmin_Load(object sender, EventArgs e)
        {
            // Database is now auto-initialized via GetConnection()
            btnServices.PerformClick();
            UpdateKioskButtonState();
            UpdateQueueButtonState();

            // Load printer settings on startup
            LoadPrinterSettings();

            // Load ticket configuration on startup
            LoadTicketConfiguration();
        }

        private void HighlightButton(Button activeButton)
        {
            foreach (Control ctrl in pnlSidebar.Controls)
            {
                if (ctrl is Button btn && btn != btnShowKiosk && btn != btnShowQueue)
                {
                    btn.BackColor = Color.DarkRed;
                    btn.ForeColor = Color.White;
                }
            }

            activeButton.BackColor = Color.White;
            activeButton.ForeColor = Color.DarkRed;
        }

        private void btnServices_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucServices { Dock = DockStyle.Fill });
        }

        private void btnPackages_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucPackages { Dock = DockStyle.Fill });
        }

        private void btnAddons_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucAddOns { Dock = DockStyle.Fill });
        }

        private void btnBarbers_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucBarbers { Dock = DockStyle.Fill });
        }

        private void btnShowKiosk_Click(object sender, EventArgs e)
        {
            try
            {
                if (kioskVisible && kioskForm != null && !kioskForm.IsDisposed)
                {
                    kioskForm.Hide();
                    kioskVisible = false;
                }
                else
                {
                    if (kioskForm == null || kioskForm.IsDisposed)
                    {
                        // Create new kiosk form with the required reservations parameter
                        kioskForm = new frmKiosk(reservationsControl);
                        kioskForm.FormClosed += KioskForm_FormClosed;
                    }

                    PositionFormOnMonitor(kioskForm, 1);
                    kioskForm.Show();
                    kioskForm.BringToFront();
                    kioskVisible = true;
                }

                UpdateKioskButtonState();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error managing kiosk: {ex.Message}", "Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
                kioskForm = null;
                kioskVisible = false;
                UpdateKioskButtonState();
            }
        }

        private void UpdateKioskButtonState()
        {
            if (btnShowKiosk.InvokeRequired)
            {
                btnShowKiosk.Invoke(new Action(UpdateKioskButtonState));
                return;
            }

            if (kioskVisible)
            {
                btnShowKiosk.BackColor = Color.Green;
                btnShowKiosk.ForeColor = Color.White;
                btnShowKiosk.Text = "Hide Kiosk";
            }
            else
            {
                btnShowKiosk.BackColor = Color.DarkRed;
                btnShowKiosk.ForeColor = Color.White;
                btnShowKiosk.Text = "Show Kiosk";
            }
        }

        private void btnShowQueue_Click(object sender, EventArgs e)
        {
            try
            {
                if (queueVisible && queueDisplayForm != null && !queueDisplayForm.IsDisposed)
                {
                    queueDisplayForm.Hide();
                    queueVisible = false;
                }
                else
                {
                    if (queueDisplayForm == null || queueDisplayForm.IsDisposed)
                    {
                        queueDisplayForm = new frmQueueDisplay();
                        queueDisplayForm.FormClosed += QueueForm_FormClosed;
                    }

                    int monitorIndex = Screen.AllScreens.Length >= 3 ? 2 : 1;
                    PositionFormOnMonitor(queueDisplayForm, monitorIndex);
                    queueDisplayForm.Show();
                    queueDisplayForm.BringToFront();
                    queueVisible = true;
                }

                UpdateQueueButtonState();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error managing queue: {ex.Message}", "Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
                queueDisplayForm = null;
                queueVisible = false;
                UpdateQueueButtonState();
            }
        }

        private void UpdateQueueButtonState()
        {
            if (btnShowQueue.InvokeRequired)
            {
                btnShowQueue.Invoke(new Action(UpdateQueueButtonState));
                return;
            }

            if (queueVisible)
            {
                btnShowQueue.BackColor = Color.Blue;
                btnShowQueue.ForeColor = Color.White;
                btnShowQueue.Text = "Hide Queue";
            }
            else
            {
                btnShowQueue.BackColor = Color.DarkRed;
                btnShowQueue.ForeColor = Color.White;
                btnShowQueue.Text = "Show Queue";
            }
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to logout?",
                "Logout Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                if (kioskForm != null && !kioskForm.IsDisposed)
                {
                    kioskForm.Close();
                }

                if (queueDisplayForm != null && !queueDisplayForm.IsDisposed)
                {
                    queueDisplayForm.Close();
                }

                _loginForm.ClearLoginFields();
                _loginForm.Show();
                this.Hide();
            }
        }

        private void btnChairs_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucChairs { Dock = DockStyle.Fill });
        }

        private void btnReservations_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            reservationsControl.Dock = DockStyle.Fill;
            pnlMain.Controls.Add(reservationsControl);

            // Check for 100+ done reservations before loading
            CheckDoneReservationsCount();

            // Then load the reservations
            reservationsControl.LoadReservations();
        }

        private void btnReports_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucReports { Dock = DockStyle.Fill });
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            HighlightButton((Button)sender);
            pnlMain.Controls.Clear();
            pnlMain.Controls.Add(new ucSettings { Dock = DockStyle.Fill });
        }

        private void PositionFormOnMonitor(Form form, int monitorIndex)
        {
            if (form == null || form.IsDisposed) return;

            Screen[] screens = Screen.AllScreens;

            if (monitorIndex < screens.Length)
            {
                form.StartPosition = FormStartPosition.Manual;
                form.Location = screens[monitorIndex].WorkingArea.Location;
                form.Size = screens[monitorIndex].Bounds.Size;
                form.WindowState = FormWindowState.Normal;
                form.FormBorderStyle = FormBorderStyle.None;
                form.TopMost = true;
            }
            else
            {
                int lastMonitor = screens.Length - 1;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = screens[lastMonitor].WorkingArea.Location;
                form.Size = screens[lastMonitor].Bounds.Size;
                form.WindowState = FormWindowState.Normal;
                form.FormBorderStyle = FormBorderStyle.None;
                form.TopMost = true;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            HotkeyManager.CleanupFormHotkeys("frmAdmin");

            if (kioskForm != null && !kioskForm.IsDisposed)
            {
                kioskForm.Close();
            }

            if (queueDisplayForm != null && !queueDisplayForm.IsDisposed)
            {
                queueDisplayForm.Close();
            }

            // If frmLogin is still hidden (user closed admin without using Logout),
            // show it so the application doesn't just vanish silently.
            if (_loginForm != null && !_loginForm.IsDisposed && !_loginForm.Visible)
            {
                _loginForm.ClearLoginFields();
                _loginForm.Show();
            }

            base.OnFormClosing(e);
        }

        private void BtnPrinterConfig_Click(object sender, EventArgs e)
        {
            ShowPrinterConfig((Button)sender);
        }

        private void btnTickets_Click(object sender, EventArgs e)
        {
            ShowTicketConfig((Button)sender);
        }

        // Add Printer Configuration Button
        private void AddPrinterButton()
        {
            var btnPrinterConfig = new Button();
            btnPrinterConfig.Text = "🖨️ Printer";
            btnPrinterConfig.BackColor = Color.FromArgb(70, 130, 180);
            btnPrinterConfig.ForeColor = Color.White;
            btnPrinterConfig.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            btnPrinterConfig.Location = new Point(10, 340);
            btnPrinterConfig.Size = new Size(120, 40);
            btnPrinterConfig.Click += (sender, e) => ShowPrinterConfig((Button)sender);
            btnPrinterConfig.FlatStyle = FlatStyle.Flat;
            btnPrinterConfig.FlatAppearance.BorderSize = 0;

            pnlSidebar.Controls.Add(btnPrinterConfig);
        }

        // Add Ticket Configuration Button
        private void AddTicketConfigButton()
        {
            var btnTicketConfig = new Button();
            btnTicketConfig.Text = "🎫 Tickets";
            btnTicketConfig.BackColor = Color.FromArgb(46, 204, 113);
            btnTicketConfig.ForeColor = Color.White;
            btnTicketConfig.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            btnTicketConfig.Location = new Point(10, 390);
            btnTicketConfig.Size = new Size(120, 40);
            btnTicketConfig.Click += (sender, e) => ShowTicketConfig((Button)sender);
            btnTicketConfig.FlatStyle = FlatStyle.Flat;
            btnTicketConfig.FlatAppearance.BorderSize = 0;

            pnlSidebar.Controls.Add(btnTicketConfig);
        }

        // Show Printer Configuration Dialog
        private void ShowPrinterConfig(Button senderButton = null)
        {
            if (senderButton != null)
            {
                HighlightButton(senderButton);
            }

            pnlMain.Controls.Clear();

            var printerControl = new ucPrinterConfig();
            printerControl.Dock = DockStyle.Fill;
            pnlMain.Controls.Add(printerControl);
        }

        // Show Ticket Configuration Dialog
        private void ShowTicketConfig(Button senderButton = null)
        {
            if (senderButton != null)
            {
                HighlightButton(senderButton);
            }

            pnlMain.Controls.Clear();

            var ticketControl = new ucTicketConfig();
            ticketControl.Dock = DockStyle.Fill;
            pnlMain.Controls.Add(ticketControl);
        }

        // Load Printer Settings
        private void LoadPrinterSettings()
        {
            try
            {
                // Load printer settings from database
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT PrinterName FROM Settings WHERE SettingID = 1", conn))
                    {
                        var result = cmd.ExecuteScalar();
                        if (result != null && result != DBNull.Value)
                        {
                            string printerName = result.ToString();
                            // Only use SetPrinterName if the method exists
                            // PrinterManager.SetPrinterName(printerName);
                            Console.WriteLine($"Loaded printer: {printerName}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading printer settings: {ex.Message}");
            }
        }

        // Load Ticket Configuration
        private void LoadTicketConfiguration()
        {
            try
            {
                // Ticket configuration is stored in the Configuration table
                using (var conn = Database.GetConnection())
                {
                    // Just log that we're checking for configuration
                    Console.WriteLine("Ticket configuration available in database.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading ticket configuration: {ex.Message}");
            }
        }

        #region Done Reservations Check
        // Method to check for 100+ done reservations
        private void CheckDoneReservationsCount()
        {
            try
            {
                int doneCount = GetDoneReservationsCount();

                if (doneCount >= 100)
                {
                    ShowReservationsNotification(doneCount);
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
                // Call the export method from reservationsControl
                if (reservationsControl != null)
                {
                    // You might need to make the ExportDoneReservations method public or create a public wrapper
                    ExportDoneReservationsFromDatabase();
                }
            }
            else if (result == DialogResult.No)
            {
                // Set timer to remind after 30 minutes
                SetReminderTimer();
            }
        }

        private void ExportDoneReservationsFromDatabase()
        {
            try
            {
                // Create a simplified export process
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
                        System.IO.File.WriteAllText(saveFileDialog.FileName, csvContent, System.Text.Encoding.UTF8);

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
            System.Text.StringBuilder csvContent = new System.Text.StringBuilder();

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

        private void SetReminderTimer()
        {
            var reminderTimer = new Timer();
            reminderTimer.Interval = 30 * 60 * 1000; // 30 minutes
            reminderTimer.Tick += (s, e) =>
            {
                reminderTimer.Stop();
                reminderTimer.Dispose();
                CheckDoneReservationsCount();
            };
            reminderTimer.Start();

            MessageBox.Show("You will be reminded again in 30 minutes.", "Reminder Set",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        #endregion
    }
}