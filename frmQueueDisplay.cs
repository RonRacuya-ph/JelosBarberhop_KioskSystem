using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class frmQueueDisplay : Form
    {
        private Timer refreshTimer;
        private Timer barberRefreshTimer;

        // Arrays to hold the labels for each station's next tickets
        private List<Label>[] stationNextTickets = new List<Label>[8];
        private string[] stationNames = { "Chair 1", "Chair 2", "Chair 3", "Chair 4", "Chair 5", "Chair 6", "Chair 7", "Chair 8" };

        // Pico Button Manager
        private PicoButtonManager picoManager;
        private ucSettings settingsControl;
        private GlobalKeyboardHook globalHook;

        // Per-chair cooldown tracking (used by keyboard path to match Pico button cooldown)
        private Dictionary<int, DateTime> chairLastPressTimes = new Dictionary<int, DateTime>();
        private int _cachedCooldownSeconds = 3; // cached so we don't hit DB on every keypress

        public void UpdateCooldownSeconds(int seconds)
        {
            _cachedCooldownSeconds = Math.Max(1, Math.Min(60, seconds));
            if (globalHook != null)
                globalHook.UpdateCooldown(_cachedCooldownSeconds);
        }

        public void ClearAllCooldowns()
        {
            chairLastPressTimes.Clear();
            if (globalHook != null)
                globalHook.ClearAllCooldowns();
        }

        public frmQueueDisplay()
        {
            InitializeComponent();

            // Initialize Database
            Database.Initialize();

            InitializeNextTickets(); // Initialize the 40 next ticket labels
            InitializeTimers();
            InitializePicoManager();
            SetupForm();
            LoadKeyBindings();
            InitializeGlobalHook();
            _cachedCooldownSeconds = Database.GetButtonCooldown();
        }

        private void LoadKeyBindings()
        {
            try
            {
                settingsControl = new ucSettings();
                settingsControl.RefreshBindingsDisplay();
                Console.WriteLine("✅ Key bindings loaded from settings");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Error loading key bindings: {ex.Message}");
                settingsControl = new ucSettings();
            }
        }

        private void InitializeGlobalHook()
        {
            try
            {
                globalHook = new GlobalKeyboardHook();
                globalHook.KeyPressed += GlobalHook_KeyPressed;
                globalHook.Hook();

                Console.WriteLine("🎮 Global keyboard hook ready for Pico buttons");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"⚠️ Global hook failed: {ex.Message}");
                Console.WriteLine("Pico buttons will only work when queue display has focus");
            }
        }

        private void GlobalHook_KeyPressed(object sender, KeyPressedEventArgs e)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<object, KeyPressedEventArgs>(GlobalHook_KeyPressed), sender, e);
                return;
            }

            Console.WriteLine($"🎮 Global hook: Pico key pressed: {e.KeyCode}");

            ForceImmediateRefresh();

            if (settingsControl != null)
            {
                int chairNumber = settingsControl.GetChairFromKey(e.KeyCode);

                if (chairNumber > 0)
                {
                    Console.WriteLine($"🎮 Processing Chair {chairNumber}");
                    ProcessChairButtonWithCooldown(chairNumber);
                }
                else
                {
                    Console.WriteLine($"🎮 Key {e.KeyCode} not bound to any chair");
                }
            }
            else
            {
                Console.WriteLine("🎮 Settings control not initialized");
            }
        }

        private void InitializePicoManager()
        {
            try
            {
                picoManager = new PicoButtonManager();
                picoManager.ButtonPressed += PicoManager_ButtonPressed;
                picoManager.ConnectionStatusChanged += PicoManager_ConnectionStatusChanged;
                picoManager.SetQueueDisplay(this);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Pico manager initialization failed: {ex.Message}");
            }
        }

        private void PicoManager_ButtonPressed(object sender, string message)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new EventHandler<string>(PicoManager_ButtonPressed), sender, message);
                return;
            }

            Console.WriteLine($"Queue Display: {message}");
            ManualRefresh();
        }

        private void PicoManager_ConnectionStatusChanged(object sender, string status)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new EventHandler<string>(PicoManager_ConnectionStatusChanged), sender, status);
                return;
            }

            Console.WriteLine($"Pico Status: {status}");
        }

        private void InitializeNextTickets()
        {
            // Initialize the lists
            for (int i = 0; i < 8; i++)
            {
                stationNextTickets[i] = new List<Label>();
            }

            // Clear existing controls
            pnlNext.Controls.Clear();

            // Create a table layout for the middle section
            TableLayoutPanel tblNext = new TableLayoutPanel();
            tblNext.Dock = DockStyle.Fill;
            tblNext.ColumnCount = 8; // 8 stations
            tblNext.RowCount = 5;    // 5 tickets per station

            // Set column widths
            for (int i = 0; i < 8; i++)
            {
                tblNext.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12.5f));
            }

            // Set row heights
            for (int i = 0; i < 5; i++)
            {
                tblNext.RowStyles.Add(new RowStyle(SizeType.Percent, 20f));
            }

            // Create labels for each station and each ticket
            for (int station = 0; station < 8; station++)
            {
                for (int ticket = 0; ticket < 5; ticket++)
                {
                    Label lblTicket = new Label();
                    lblTicket.Dock = DockStyle.Fill;
                    lblTicket.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                    lblTicket.ForeColor = Color.White;
                    lblTicket.TextAlign = ContentAlignment.MiddleCenter;
                    lblTicket.Text = $"Next {ticket + 1}: -----";
                    lblTicket.AutoEllipsis = true;

                    // Add to table
                    tblNext.Controls.Add(lblTicket, station, ticket);

                    // Store in our array for later reference
                    stationNextTickets[station].Add(lblTicket);
                }
            }

            // Add column headers WITH NUMBERS
            TableLayoutPanel tblHeaders = new TableLayoutPanel();
            tblHeaders.Dock = DockStyle.Top;
            tblHeaders.Height = 30;
            tblHeaders.ColumnCount = 8;

            for (int i = 0; i < 8; i++)
            {
                tblHeaders.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12.5f));

                Label lblHeader = new Label();
                lblHeader.Dock = DockStyle.Fill;
                lblHeader.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
                lblHeader.ForeColor = Color.Gold;
                lblHeader.TextAlign = ContentAlignment.MiddleCenter;
                lblHeader.Text = $"Chair {i + 1}"; // Now shows "Chair 1", "Chair 2", etc.

                tblHeaders.Controls.Add(lblHeader, i, 0);
            }

            // Add headers and tickets to the panel
            pnlNext.Controls.Add(tblNext);
            pnlNext.Controls.Add(tblHeaders);
        }

        // Method to update a specific next ticket
        public void UpdateNextTicket(int stationIndex, int ticketIndex, string ticketNumber)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int, int, string>(UpdateNextTicket), stationIndex, ticketIndex, ticketNumber);
                return;
            }

            if (stationIndex >= 0 && stationIndex < 8 &&
                ticketIndex >= 0 && ticketIndex < 5)
            {
                stationNextTickets[stationIndex][ticketIndex].Text = $"Next {ticketIndex + 1}: {ticketNumber}";
            }
        }

        // Method to clear all next tickets for a station
        public void ClearStationNextTickets(int stationIndex)
        {
            if (stationIndex >= 0 && stationIndex < 8)
            {
                for (int i = 0; i < 5; i++)
                {
                    UpdateNextTicket(stationIndex, i, "-----");
                }
            }
        }

        private void InitializeTimers()
        {
            // Queue data refresh timer (every 2 seconds)
            refreshTimer = new Timer();
            refreshTimer.Interval = 2000;
            refreshTimer.Tick += RefreshTimer_Tick;
            refreshTimer.Start();

            // Barber names refresh timer (every 30 seconds)
            barberRefreshTimer = new Timer();
            barberRefreshTimer.Interval = 30000;
            barberRefreshTimer.Tick += BarberRefreshTimer_Tick;
            barberRefreshTimer.Start();
        }

        private void BarberRefreshTimer_Tick(object sender, EventArgs e)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke(new Action(RefreshBarberNames));
            }
        }

        public void RefreshBarberNames()
        {
            try
            {
                // Get chairs from Database
                var chairs = Database.LoadChairs();

                foreach (var chair in chairs)
                {
                    int chairId = Convert.ToInt32(chair["ChairID"]);
                    string chairName = chair["ChairName"]?.ToString() ?? $"Chair {chairId}";
                    string barberName = chair["BarberName"]?.ToString() ?? "";
                    bool isAvailable = Convert.ToBoolean(chair["IsAvailable"]);

                    string displayText;

                    if (!isAvailable)
                    {
                        displayText = $"Chair {chairId}\nNOT AVAILABLE";
                    }
                    else if (string.IsNullOrEmpty(barberName))
                    {
                        displayText = $"Chair {chairId}\n---";
                    }
                    else
                    {
                        displayText = $"Chair {chairId}\n{barberName}";
                    }

                    UpdateStationDisplay(chairId, displayText);

                    if (chairId >= 1 && chairId <= 8)
                    {
                        string headerText = $"Chair {chairId}";
                        stationNames[chairId - 1] = headerText;
                    }
                }

                UpdateColumnHeaders();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error refreshing barber names: {ex.Message}");
                SetDefaultNames();
            }
        }

        private void UpdateColumnHeaders()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(UpdateColumnHeaders));
                return;
            }

            if (pnlNext.Controls.Count >= 2 && pnlNext.Controls[1] is TableLayoutPanel headersPanel)
            {
                for (int i = 0; i < 8 && i < headersPanel.Controls.Count; i++)
                {
                    if (headersPanel.Controls[i] is Label headerLabel)
                    {
                        bool isNotAvailable = false;
                        switch (i + 1)
                        {
                            case 1: isNotAvailable = lblBarber1Name.Text.Contains("NOT AVAILABLE"); break;
                            case 2: isNotAvailable = lblBarber2Name.Text.Contains("NOT AVAILABLE"); break;
                            case 3: isNotAvailable = lblBarber3Name.Text.Contains("NOT AVAILABLE"); break;
                            case 4: isNotAvailable = lblBarber4Name.Text.Contains("NOT AVAILABLE"); break;
                            case 5: isNotAvailable = lblBarber5Name.Text.Contains("NOT AVAILABLE"); break;
                            case 6: isNotAvailable = lblBarber6Name.Text.Contains("NOT AVAILABLE"); break;
                            case 7: isNotAvailable = lblStylist1Name.Text.Contains("NOT AVAILABLE"); break;
                            case 8: isNotAvailable = lblStylist2Name.Text.Contains("NOT AVAILABLE"); break;
                        }

                        headerLabel.Text = stationNames[i];
                        headerLabel.ForeColor = isNotAvailable ? Color.Gray : Color.Gold;
                    }
                }
            }
        }

        private void SetupForm()
        {
            SetFormToThirdScreen();
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.Black;
            this.KeyPreview = true;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.DoubleBuffered = true;
            InitializeDisplay();
        }

        private void SetFormToThirdScreen()
        {
            if (Screen.AllScreens.Length >= 3)
            {
                Screen thirdScreen = Screen.AllScreens[2];
                this.Location = thirdScreen.Bounds.Location;
                this.Size = thirdScreen.Bounds.Size;
                this.WindowState = FormWindowState.Normal;
            }
            else if (Screen.AllScreens.Length == 2)
            {
                Screen secondScreen = Screen.AllScreens[1];
                this.Location = secondScreen.Bounds.Location;
                this.Size = secondScreen.Bounds.Size;
                this.WindowState = FormWindowState.Normal;
            }
            else
            {
                this.WindowState = FormWindowState.Maximized;
            }
        }

        private void InitializeDisplay()
        {
            RefreshBarberNames();
            ResetAllDisplays();
        }

        private void SetDefaultNames()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(SetDefaultNames));
                return;
            }

            lblBarber1Name.Text = "CHAIR 1\n---";
            lblBarber1Name.ForeColor = Color.White;

            lblBarber2Name.Text = "CHAIR 2\n---";
            lblBarber2Name.ForeColor = Color.White;

            lblBarber3Name.Text = "CHAIR 3\n---";
            lblBarber3Name.ForeColor = Color.White;

            lblBarber4Name.Text = "CHAIR 4\n---";
            lblBarber4Name.ForeColor = Color.White;

            lblBarber5Name.Text = "CHAIR 5\n---";
            lblBarber5Name.ForeColor = Color.White;

            lblBarber6Name.Text = "CHAIR 6\n---";
            lblBarber6Name.ForeColor = Color.White;

            lblStylist1Name.Text = "CHAIR 7\n---";
            lblStylist1Name.ForeColor = Color.White;

            lblStylist2Name.Text = "CHAIR 8\n---";
            lblStylist2Name.ForeColor = Color.White;

            for (int i = 0; i < 8; i++)
            {
                stationNames[i] = $"Chair {i + 1}";
            }
            UpdateColumnHeaders();
        }

        private void UpdateStationDisplay(int chairId, string displayText)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int, string>(UpdateStationDisplay), chairId, displayText);
                return;
            }

            bool isNotAvailable = displayText.Contains("NOT AVAILABLE");

            switch (chairId)
            {
                case 1:
                    lblBarber1Name.Text = displayText;
                    lblBarber1Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 2:
                    lblBarber2Name.Text = displayText;
                    lblBarber2Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 3:
                    lblBarber3Name.Text = displayText;
                    lblBarber3Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 4:
                    lblBarber4Name.Text = displayText;
                    lblBarber4Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 5:
                    lblBarber5Name.Text = displayText;
                    lblBarber5Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 6:
                    lblBarber6Name.Text = displayText;
                    lblBarber6Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 7:
                    lblStylist1Name.Text = displayText;
                    lblStylist1Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
                case 8:
                    lblStylist2Name.Text = displayText;
                    lblStylist2Name.ForeColor = isNotAvailable ? Color.Gray : Color.White;
                    break;
            }
        }

        public void ForceImmediateRefresh()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(ForceImmediateRefresh));
                return;
            }

            Console.WriteLine("Forcing immediate refresh...");

            if (refreshTimer != null && refreshTimer.Enabled)
            {
                refreshTimer.Stop();
            }

            RefreshQueueData();

            if (refreshTimer != null)
            {
                refreshTimer.Start();
            }
        }

        public void ProcessChairButton(int chairId)
        {
            try
            {
                Console.WriteLine($"=== Processing Chair {chairId} Button ===");
                Console.WriteLine($"Source: {(globalHook != null ? "Global Hook" : "Keyboard Input")}");

                ForceImmediateRefresh();

                // Use the new optimized database methods
                string currentTicket = Database.GetOngoingTicketForChair(chairId);
                List<string> nextTickets = Database.GetNextTicketsForChair(chairId, 1);
                string nextTicket = nextTickets.Count > 0 ? nextTickets[0] : null;

                Console.WriteLine($"Current ticket: {currentTicket ?? "None"}");
                Console.WriteLine($"Next ticket: {nextTicket ?? "None"}");

                if (!string.IsNullOrEmpty(currentTicket))
                {
                    // Use the new method to update by ticket number
                    Database.UpdateReservationStatusByTicket(currentTicket, "Done");
                    Console.WriteLine($"Completed: {currentTicket}");
                }

                if (!string.IsNullOrEmpty(nextTicket))
                {
                    // Use the new method to update by ticket number
                    Database.UpdateReservationStatusByTicket(nextTicket, "Ongoing");
                    Console.WriteLine($"Started: {nextTicket}");
                }

                ForceImmediateRefresh();

                Console.WriteLine($"Processed Chair {chairId} button");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error processing Chair {chairId}: {ex.Message}");
                ForceImmediateRefresh();
            }
        }

        public void AdvanceChairQueue(int chairId, string chairName)
        {
            ProcessChairButtonWithCooldown(chairId);
        }

        private void StartService(int staffId, string ticketNumber)
        {
            try
            {
                // Use the new optimized method
                Database.UpdateReservationStatusByTicket(ticketNumber, "Ongoing");

                UpdateChairDisplay(staffId, ticketNumber);
                ManualRefresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error starting service: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void CompleteService(int staffId, string ticketNumber)
        {
            try
            {
                // Use the new optimized method
                Database.UpdateReservationStatusByTicket(ticketNumber, "Done");

                ClearService(staffId);
                ManualRefresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error completing service: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearService(int staffId)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int>(ClearService), staffId);
                return;
            }

            string displayText = "Now Serving: ---";
            switch (staffId)
            {
                case 1: lblBarber1Ticket.Text = displayText; break;
                case 2: lblBarber2Ticket.Text = displayText; break;
                case 3: lblBarber3Ticket.Text = displayText; break;
                case 4: lblBarber4Ticket.Text = displayText; break;
                case 5: lblBarber5Ticket.Text = displayText; break;
                case 6: lblBarber6Ticket.Text = displayText; break;
                case 7: lblStylist1Ticket.Text = displayText; break;
                case 8: lblStylist2Ticket.Text = displayText; break;
            }
        }

        private void CompleteCurrentService()
        {
            try
            {
                var ongoingServices = Database.GetOngoingServices();
                if (ongoingServices.Count > 0)
                {
                    var firstService = ongoingServices.First();
                    int chairId = int.Parse(firstService.Key);
                    string ticketNumber = firstService.Value;

                    Database.UpdateReservationStatusByTicket(ticketNumber, "Done");
                    ClearService(chairId);
                    ManualRefresh();
                }
                else
                {
                    MessageBox.Show("No ongoing services found", "Info",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error completing current service: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearAllServices()
        {
            try
            {
                // Use the new optimized method
                Database.CompleteAllOngoingServices();

                ResetAllDisplays();
                ManualRefresh();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error clearing all services: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshTimer_Tick(object sender, EventArgs e)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                this.BeginInvoke(new Action(RefreshQueueData));
            }
        }

        private void RefreshQueueData()
        {
            if (this.IsDisposed || !this.IsHandleCreated)
                return;

            try
            {
                // Use the new optimized method for ongoing services
                var ongoingServices = Database.GetOngoingServices();

                ResetAllDisplays();

                // Update ongoing services using optimized dictionary
                foreach (var service in ongoingServices)
                {
                    if (int.TryParse(service.Key, out int chairId))
                    {
                        string ticketNumber = service.Value;
                        UpdateChairDisplay(chairId, ticketNumber);
                    }
                }

                // Update next tickets for each chair (1-8)
                for (int chairId = 1; chairId <= 8; chairId++)
                {
                    // Use the new optimized method for next tickets
                    var nextTickets = Database.GetNextTicketsForChair(chairId, 5);

                    int stationIndex = chairId - 1;
                    ClearStationNextTickets(stationIndex);

                    for (int i = 0; i < nextTickets.Count && i < 5; i++)
                    {
                        UpdateNextTicket(stationIndex, i, nextTickets[i]);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Queue refresh error: {ex.Message}");
                ShowErrorState();
            }
        }

        private void ShowWaitingForData()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(ShowWaitingForData));
                return;
            }

            ResetAllDisplays();
            lblBarber1Ticket.Text = "Waiting for Data...";
        }

        private void ShowNoStatusColumn()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(ShowNoStatusColumn));
                return;
            }

            ResetAllDisplays();
            lblBarber1Ticket.Text = "Please add Status column to Reservations table";
        }

        private void ShowErrorState()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(ShowErrorState));
                return;
            }

            ResetAllDisplays();
            lblBarber1Ticket.Text = "System Offline";
        }

        private void UpdateChairDisplay(int chairId, string ticketNumber)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<int, string>(UpdateChairDisplay), chairId, ticketNumber);
                return;
            }

            string displayText = $"Now Serving:\n{ticketNumber}";

            switch (chairId)
            {
                case 1: lblBarber1Ticket.Text = displayText; break;
                case 2: lblBarber2Ticket.Text = displayText; break;
                case 3: lblBarber3Ticket.Text = displayText; break;
                case 4: lblBarber4Ticket.Text = displayText; break;
                case 5: lblBarber5Ticket.Text = displayText; break;
                case 6: lblBarber6Ticket.Text = displayText; break;
                case 7: lblStylist1Ticket.Text = displayText; break;
                case 8: lblStylist2Ticket.Text = displayText; break;
            }
        }

        private void ResetAllDisplays()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(ResetAllDisplays));
                return;
            }

            lblBarber1Ticket.Text = "Now Serving: ---";
            lblBarber2Ticket.Text = "Now Serving: ---";
            lblBarber3Ticket.Text = "Now Serving: ---";
            lblBarber4Ticket.Text = "Now Serving: ---";
            lblBarber5Ticket.Text = "Now Serving: ---";
            lblBarber6Ticket.Text = "Now Serving: ---";
            lblStylist1Ticket.Text = "Now Serving: ---";
            lblStylist2Ticket.Text = "Now Serving: ---";

            for (int station = 0; station < 8; station++)
            {
                for (int ticket = 0; ticket < 5; ticket++)
                {
                    UpdateNextTicket(station, ticket, "-----");
                }
            }
        }

        private void frmQueueDisplay_Load(object sender, EventArgs e)
        {
            if (this.IsHandleCreated)
            {
                this.BeginInvoke(new Action(() =>
                {
                    RefreshQueueData();
                    if (refreshTimer != null && !refreshTimer.Enabled)
                    {
                        refreshTimer.Start();
                    }
                    if (barberRefreshTimer != null && !barberRefreshTimer.Enabled)
                    {
                        barberRefreshTimer.Start();
                    }
                }));
            }
        }

        public void ManualRefresh()
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                if (this.InvokeRequired)
                {
                    this.BeginInvoke(new Action(ManualRefresh));
                }
                else
                {
                    RefreshQueueData();
                }
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (refreshTimer != null)
            {
                refreshTimer.Stop();
                refreshTimer.Tick -= RefreshTimer_Tick;
                refreshTimer.Dispose();
                refreshTimer = null;
            }

            if (barberRefreshTimer != null)
            {
                barberRefreshTimer.Stop();
                barberRefreshTimer.Tick -= BarberRefreshTimer_Tick;
                barberRefreshTimer.Dispose();
                barberRefreshTimer = null;
            }

            picoManager?.Dispose();

            if (globalHook != null)
            {
                try
                {
                    globalHook.KeyPressed -= GlobalHook_KeyPressed;
                    globalHook.Unhook();
                    globalHook = null;
                    Console.WriteLine("🎮 Global hook cleaned up");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error cleaning up global hook: {ex.Message}");
                }
            }

            base.OnFormClosing(e);
        }

        protected override void OnDoubleClick(EventArgs e)
        {
            this.Close();
        }

        private bool IsChairInCooldown(int chairId)
        {
            if (!chairLastPressTimes.ContainsKey(chairId))
                return false;
            return (DateTime.Now - chairLastPressTimes[chairId]).TotalSeconds < _cachedCooldownSeconds;
        }

        private void RecordChairPress(int chairId)
        {
            chairLastPressTimes[chairId] = DateTime.Now;
        }

        public void ProcessChairButtonWithCooldown(int chairId)
        {
            if (IsChairInCooldown(chairId))
                return;
            RecordChairPress(chairId);
            ProcessChairButton(chairId);
        }

        private void UseDefaultHotkeys(KeyEventArgs e)
        {
            if (e.Control && e.Shift)
            {
                ForceImmediateRefresh();

                switch (e.KeyCode)
                {
                    case Keys.D1: ProcessChairButtonWithCooldown(1); break;
                    case Keys.D2: ProcessChairButtonWithCooldown(2); break;
                    case Keys.D3: ProcessChairButtonWithCooldown(3); break;
                    case Keys.D4: ProcessChairButtonWithCooldown(4); break;
                    case Keys.D5: ProcessChairButtonWithCooldown(5); break;
                    case Keys.D6: ProcessChairButtonWithCooldown(6); break;
                    case Keys.D7: ProcessChairButtonWithCooldown(7); break;
                    case Keys.D8: ProcessChairButtonWithCooldown(8); break;
                }
            }
            else if (e.Control)
            {
                switch (e.KeyCode)
                {
                    case Keys.D1: ShowStaffControlForm(1, "CHAIR 1"); break;
                    case Keys.D2: ShowStaffControlForm(2, "CHAIR 2"); break;
                    case Keys.D3: ShowStaffControlForm(3, "CHAIR 3"); break;
                    case Keys.D4: ShowStaffControlForm(4, "CHAIR 4"); break;
                    case Keys.D5: ShowStaffControlForm(5, "CHAIR 5"); break;
                    case Keys.D6: ShowStaffControlForm(6, "CHAIR 6"); break;
                    case Keys.D7: ShowStaffControlForm(7, "CHAIR 7"); break;
                    case Keys.D8: ShowStaffControlForm(8, "CHAIR 8"); break;
                }
            }
            else if (e.Alt)
            {
                switch (e.KeyCode)
                {
                    case Keys.C: CompleteCurrentService(); break;
                    case Keys.R: ManualRefresh(); break;
                    case Keys.X: ClearAllServices(); break;
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);

            if (settingsControl == null)
            {
                LoadKeyBindings();

                if (settingsControl == null)
                {
                    UseDefaultHotkeys(e);
                    return;
                }
            }

            int chairNumber = settingsControl.GetChairFromKey(e.KeyCode);

            if (chairNumber > 0)
            {
                Console.WriteLine($"Keyboard: Pico key pressed: {e.KeyCode}, Chair={chairNumber}");

                ForceImmediateRefresh();
                ProcessChairButtonWithCooldown(chairNumber);
                return;
            }

            UseDefaultHotkeys(e);
        }

        private void ShowStaffControlForm(int staffId, string staffName)
        {
            using (var controlForm = new Form()
            {
                Text = staffName + " Control",
                Size = new Size(300, 200),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblTicket = new Label() { Text = "Ticket Number:", Location = new Point(20, 20), AutoSize = true };
                var txtTicket = new TextBox() { Location = new Point(120, 20), Width = 150 };

                var btnStart = new Button() { Text = "Start Service", Location = new Point(20, 60), Width = 120 };
                var btnComplete = new Button() { Text = "Complete", Location = new Point(150, 60), Width = 120 };
                var btnClear = new Button() { Text = "Clear", Location = new Point(20, 100), Width = 250 };

                // Use the new optimized method to get next tickets
                var nextTickets = Database.GetNextTicketsForChair(staffId, 1);
                if (nextTickets.Count > 0)
                {
                    txtTicket.Text = nextTickets[0];
                }

                btnStart.Click += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(txtTicket.Text))
                    {
                        // Use the new optimized method
                        Database.UpdateReservationStatusByTicket(txtTicket.Text, "Ongoing");
                        UpdateChairDisplay(staffId, txtTicket.Text);
                        controlForm.DialogResult = DialogResult.OK;
                    }
                    else
                    {
                        MessageBox.Show("Please enter a ticket number", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                btnComplete.Click += (s, e) =>
                {
                    if (!string.IsNullOrEmpty(txtTicket.Text))
                    {
                        // Use the new optimized method
                        Database.UpdateReservationStatusByTicket(txtTicket.Text, "Done");
                        ClearService(staffId);
                        controlForm.DialogResult = DialogResult.OK;
                    }
                };

                btnClear.Click += (s, e) =>
                {
                    ClearService(staffId);
                    controlForm.DialogResult = DialogResult.OK;
                };

                controlForm.Controls.AddRange(new Control[] { lblTicket, txtTicket, btnStart, btnComplete, btnClear });
                controlForm.ShowDialog();
            }
        }
    }
}