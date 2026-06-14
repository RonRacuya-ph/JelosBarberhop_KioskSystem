using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class frmKiosk : Form
    {
        FlowLayoutPanel flpServices, flpAddons, flpPackages, flpChairs;
        Button btnSubmit, btnClear, btnConfirm, btnCancel, btnRefresh, btnAutoSelect;
        Panel _panelConfirm;
        TextBox txtCustomerName, txtContactNumber;

        private bool isDragging = false;
        private Point dragStartPoint;

        private ReservationPrintData currentReservationPrintData;
        private object reservationsControl;

        // Store ID mappings
        private Dictionary<string, int> serviceIdMap = new Dictionary<string, int>();
        private Dictionary<string, int> packageIdMap = new Dictionary<string, int>();
        private Dictionary<string, int> chairIdMap = new Dictionary<string, int>();
        private Dictionary<string, int> addonIdMap = new Dictionary<string, int>();

        // Keyboard variables
        private Panel keyboardPanel;
        private TextBox currentFocusedTextBox;
        private Panel panelContent;
        private bool isNumericKeyboard = false;

        // Store barber limits
        private Dictionary<string, int> barberReservationCounts = new Dictionary<string, int>();

        // Constructor: Creates kiosk form with reservations control
        public frmKiosk(object reservations)
        {
            InitializeComponent();
            reservationsControl = reservations;

            // Initialize ConfigurationManager and Database
            ConfigurationManager.Initialize();
            Database.Initialize();

            BuildLayout();
        }

        // Form load event: Loads all data when kiosk opens
        private void frmKiosk_Load(object sender, EventArgs e)
        {
            // Load data asynchronously to prevent freezing
            Task.Run(() => LoadAllDataAsync());
        }

        // Async method to load all data
        private async Task LoadAllDataAsync()
        {
            // Invoke on UI thread if needed
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(async () => await LoadAllDataAsync()));
                return;
            }

            // Show loading indicator
            ShowLoadingIndicator(true);

            // Load data in a background task to prevent UI freezing
            await Task.Run(() =>
            {
                LoadServices();
                LoadAddons();
                LoadPackages();
                LoadChairs();
            });

            // Hide loading indicator
            ShowLoadingIndicator(false);
        }

        // Show/hide loading indicator
        private void ShowLoadingIndicator(bool show)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<bool>(ShowLoadingIndicator), show);
                return;
            }

            if (show)
            {
                Cursor = Cursors.WaitCursor;
                btnRefresh.Enabled = false;
                btnSubmit.Enabled = false;
                btnClear.Enabled = false;
                if (btnAutoSelect != null) btnAutoSelect.Enabled = false;
            }
            else
            {
                Cursor = Cursors.Default;
                btnRefresh.Enabled = true;
                btnSubmit.Enabled = true;
                btnClear.Enabled = true;
                if (btnAutoSelect != null) btnAutoSelect.Enabled = true;
            }
        }

        // Build layout: Creates the entire kiosk interface dynamically
        private void BuildLayout()
        {
            this.Text = "Jelo's Barbershop Kiosk";
            this.WindowState = FormWindowState.Maximized;
            this.Font = new Font("Segoe UI", 14);
            this.BackColor = Color.White;

            // Create main content panel
            panelContent = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(20, 10, 20, 20),
                BackColor = Color.White
            };
            EnableTouchScroll(panelContent);
            this.Controls.Add(panelContent);

            TableLayoutPanel tlpMain = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                ColumnCount = 1,
                Padding = new Padding(0, 0, 0, 20)
            };
            panelContent.Controls.Add(tlpMain);

            // Add textboxes at the TOP with different keyboard types
            AddTextboxSection(tlpMain, "Customer Name:", out txtCustomerName, "alphabetic");
            AddTextboxSection(tlpMain, "Contact Number:", out txtContactNumber, "numeric", "Mobile Number (09XXXXXXXXX)");

            AddSection(tlpMain, "Select Service", out flpServices);
            AddSection(tlpMain, "Select Addons", out flpAddons);
            AddSection(tlpMain, "Select Packages", out flpPackages);

            // Add chair section with Auto-Select button
            AddChairSectionWithAutoSelect(tlpMain, "Select Chair #", out flpChairs);

            BuildBottomButtons();

            // Initialize keyboard AFTER all controls are created
            InitializeKeyboard();

            // Prevent textboxes from being focused by tab or click initially
            this.Shown += (s, e) => this.ActiveControl = null;

            this.Load += frmKiosk_Load;
        }

        // Add chair section with Auto-Select button
        private void AddChairSectionWithAutoSelect(TableLayoutPanel tlp, string title, out FlowLayoutPanel flp)
        {
            // Title label
            Label lbl = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                Margin = new Padding(0, 15, 0, 8),
                AutoSize = true
            };
            tlp.Controls.Add(lbl);

            // Panel for Auto-Select button
            Panel buttonPanel = new Panel
            {
                Height = 50,
                Margin = new Padding(0, 0, 0, 5),
                AutoSize = true
            };
            tlp.Controls.Add(buttonPanel);

            // Auto-Select button
            btnAutoSelect = new Button
            {
                Text = "🚀 Auto-Select Best Available Chair",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.FromArgb(70, 130, 180),
                ForeColor = Color.White,
                Height = 45,
                Width = 350,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 0, 10, 0),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            btnAutoSelect.FlatAppearance.BorderSize = 0;
            btnAutoSelect.FlatAppearance.MouseOverBackColor = Color.FromArgb(100, 149, 237);
            btnAutoSelect.FlatAppearance.MouseDownBackColor = Color.FromArgb(65, 105, 225);
            btnAutoSelect.Click += BtnAutoSelect_Click;
            buttonPanel.Controls.Add(btnAutoSelect);

            // Flow layout for chair selection
            flp = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 10)
            };
            tlp.Controls.Add(flp);
        }

        // Auto-Select button click handler
        private void BtnAutoSelect_Click(object sender, EventArgs e)
        {
            // Find the best available chair (fewest tickets)
            AutoSelectResult bestChair = FindBestAvailableChair();

            if (bestChair == null)
            {
                MessageBox.Show("No available chairs with barbers found!", "Auto-Select",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Unselect all current chair selections
            ClearChairSelection();

            // Find and select the corresponding radio button
            foreach (Control c in flpChairs.Controls)
            {
                if (c is RadioButton rb)
                {
                    if (rb.Tag != null && Convert.ToInt32(rb.Tag) == bestChair.ChairId)
                    {
                        rb.Checked = true;
                        ShowAutoSelectSuccessMessage(bestChair.ChairName, bestChair.BarberName, bestChair.TicketCount);
                        ScrollToControl(rb);
                        return;
                    }
                }
            }

            MessageBox.Show("Chair not found in the list!", "Auto-Select",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // Find the best available chair (with fewest tickets)
        private AutoSelectResult FindBestAvailableChair()
        {
            try
            {
                var chairs = Database.LoadAvailableChairs(DateTime.Now);

                var availableChairs = chairs
                    .Where(c => {
                        bool isAvailable = Convert.ToBoolean(c["IsAvailable"]);
                        string barberName = c["BarberName"]?.ToString() ?? "";
                        return isAvailable && !string.IsNullOrEmpty(barberName) && barberName != "N/A";
                    })
                    .ToList();

                if (availableChairs.Count == 0)
                    return null;

                var barberCounts = Database.GetAllBarberReservationCounts(DateTime.Now);

                var bestChair = availableChairs
                    .Select(c => {
                        int chairId = Convert.ToInt32(c["ChairID"]);
                        string chairName = c["ChairName"]?.ToString() ?? $"Chair {chairId}";
                        string barberName = c["BarberName"]?.ToString() ?? "";
                        int ticketCount = barberCounts.ContainsKey(barberName) ? barberCounts[barberName] : 0;

                        return new AutoSelectResult
                        {
                            ChairId = chairId,
                            ChairName = chairName,
                            BarberName = barberName,
                            TicketCount = ticketCount
                        };
                    })
                    .OrderBy(c => c.TicketCount)
                    .ThenBy(c => c.ChairId)
                    .FirstOrDefault();

                return bestChair;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error finding best chair: {ex.Message}");
                return null;
            }
        }

        // Data structure for auto-select result
        private class AutoSelectResult
        {
            public int ChairId { get; set; }
            public string ChairName { get; set; }
            public string BarberName { get; set; }
            public int TicketCount { get; set; }
        }

        // Show success message for auto-selection
        private void ShowAutoSelectSuccessMessage(string chairName, string barberName, int ticketCount)
        {
            Form successForm = new Form()
            {
                Width = 450,
                Height = 200,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = "Auto-Select Complete",
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                TopMost = true,
                BackColor = Color.FromArgb(240, 248, 255)
            };

            Label messageLabel = new Label()
            {
                Text = $"✅ Auto-Selected Successfully!\n\n" +
                       $"💺 Chair: {chairName}\n" +
                       $"✂️ Barber: {barberName}\n" +
                       $"🎫 Current Tickets: {ticketCount}/5",
                Font = new Font("Segoe UI", 11),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };

            Button okButton = new Button()
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Dock = DockStyle.Bottom,
                Height = 40,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.FromArgb(70, 130, 180),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            okButton.FlatAppearance.BorderSize = 0;

            successForm.Controls.Add(messageLabel);
            successForm.Controls.Add(okButton);
            successForm.AcceptButton = okButton;

            Timer closeTimer = new Timer();
            closeTimer.Interval = 3000;
            closeTimer.Tick += (s, ev) =>
            {
                closeTimer.Stop();
                successForm.Close();
            };
            closeTimer.Start();

            successForm.ShowDialog();
        }

        // Clear current chair selection
        private void ClearChairSelection()
        {
            foreach (Control c in flpChairs.Controls)
            {
                if (c is RadioButton rb)
                    rb.Checked = false;
            }
        }

        // Initialize keyboard
        private void InitializeKeyboard()
        {
            keyboardPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 300,
                BackColor = Color.LightGray,
                Visible = false,
                Padding = new Padding(5)
            };
            this.Controls.Add(keyboardPanel);
            keyboardPanel.BringToFront();
        }

        // Build alphabetic keyboard
        private void BuildAlphabeticKeyboard()
        {
            keyboardPanel.Controls.Clear();
            isNumericKeyboard = false;

            TableLayoutPanel mainTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 10,
                RowCount = 4,
                Padding = new Padding(3),
                BackColor = Color.LightGray
            };

            for (int i = 0; i < 10; i++)
            {
                mainTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 10f));
            }

            float[] rowHeights = { 25f, 25f, 25f, 25f };
            for (int i = 0; i < 4; i++)
            {
                mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, rowHeights[i]));
            }

            string[] row1 = { "Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P" };
            for (int i = 0; i < row1.Length; i++)
            {
                AddSimpleKeyboardButton(mainTable, row1[i], 0, i, Color.White);
            }

            string[] row2 = { "A", "S", "D", "F", "G", "H", "J", "K", "L" };
            for (int i = 0; i < row2.Length; i++)
            {
                AddSimpleKeyboardButton(mainTable, row2[i], 1, i + 1, Color.White);
            }

            string[] row3 = { "Z", "X", "C", "V", "B", "N", "M" };
            for (int i = 0; i < row3.Length; i++)
            {
                AddSimpleKeyboardButton(mainTable, row3[i], 2, i + 1, Color.White);
            }

            Button deleteButton = CreateSimpleButton("⌫", Color.Orange, Color.White, 14);
            deleteButton.Click += (s, ev) => Backspace();
            mainTable.Controls.Add(deleteButton, 8, 2);
            mainTable.SetColumnSpan(deleteButton, 2);

            Button spaceButton = CreateSimpleButton("Space", Color.White, Color.Black, 12);
            spaceButton.Click += (s, ev) => AppendText(" ");
            mainTable.Controls.Add(spaceButton, 0, 3);
            mainTable.SetColumnSpan(spaceButton, 7);

            Button doneButton = CreateSimpleButton("Done", Color.Green, Color.White, 14);
            doneButton.Click += (s, ev) => HideKeyboard();
            mainTable.Controls.Add(doneButton, 7, 3);
            mainTable.SetColumnSpan(doneButton, 3);

            keyboardPanel.Controls.Add(mainTable);
        }

        // Build numeric keyboard
        private void BuildNumericKeyboard()
        {
            keyboardPanel.Controls.Clear();
            isNumericKeyboard = true;

            TableLayoutPanel mainTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 5,
                Padding = new Padding(3),
                BackColor = Color.LightGray
            };

            for (int i = 0; i < 3; i++)
            {
                mainTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33f));
            }

            float[] rowHeights = { 20f, 20f, 20f, 20f, 20f };
            for (int i = 0; i < 5; i++)
            {
                mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, rowHeights[i]));
            }

            AddSimpleKeyboardButton(mainTable, "1", 0, 0, Color.White);
            AddSimpleKeyboardButton(mainTable, "2", 0, 1, Color.White);
            AddSimpleKeyboardButton(mainTable, "3", 0, 2, Color.White);

            AddSimpleKeyboardButton(mainTable, "4", 1, 0, Color.White);
            AddSimpleKeyboardButton(mainTable, "5", 1, 1, Color.White);
            AddSimpleKeyboardButton(mainTable, "6", 1, 2, Color.White);

            AddSimpleKeyboardButton(mainTable, "7", 2, 0, Color.White);
            AddSimpleKeyboardButton(mainTable, "8", 2, 1, Color.White);
            AddSimpleKeyboardButton(mainTable, "9", 2, 2, Color.White);

            AddSimpleKeyboardButton(mainTable, "0", 3, 1, Color.White);

            Button deleteButton = CreateSimpleButton("⌫", Color.Orange, Color.White, 14);
            deleteButton.Click += (s, ev) => Backspace();
            mainTable.Controls.Add(deleteButton, 2, 3);

            Button doneButton = CreateSimpleButton("Done", Color.Green, Color.White, 14);
            doneButton.Click += (s, ev) => HideKeyboard();
            mainTable.Controls.Add(doneButton, 0, 4);
            mainTable.SetColumnSpan(doneButton, 3);

            keyboardPanel.Controls.Add(mainTable);
        }

        private Button CreateSimpleButton(string text, Color backColor, Color foreColor, int fontSize = 12)
        {
            Button button = new Button
            {
                Text = text,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
                Dock = DockStyle.Fill,
                Margin = new Padding(2),
                BackColor = backColor,
                ForeColor = foreColor,
                FlatStyle = FlatStyle.Flat,
                TextAlign = ContentAlignment.MiddleCenter
            };

            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.DarkGray;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(220, 220, 220);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(200, 200, 200);

            return button;
        }

        private void AddSimpleKeyboardButton(TableLayoutPanel table, string text, int row, int column, Color backColor)
        {
            Button button = CreateSimpleButton(text, backColor, Color.Black, 16);
            button.Click += (s, ev) => AppendText(text);
            table.Controls.Add(button, column, row);
        }

        private void ShowAlphabeticKeyboard(TextBox textBox)
        {
            currentFocusedTextBox = textBox;
            BuildAlphabeticKeyboard();
            keyboardPanel.Visible = true;
            keyboardPanel.BringToFront();
            ScrollToControl(currentFocusedTextBox);
        }

        private void ShowNumericKeyboard(TextBox textBox)
        {
            currentFocusedTextBox = textBox;
            BuildNumericKeyboard();
            keyboardPanel.Visible = true;
            keyboardPanel.BringToFront();
            ScrollToControl(currentFocusedTextBox);
        }

        private new void ScrollToControl(Control control)
        {
            Point controlPosition = control.Parent.PointToScreen(control.Location);
            Point panelPosition = panelContent.PointToScreen(Point.Empty);

            int relativeY = controlPosition.Y - panelPosition.Y;

            if (relativeY > panelContent.Height / 2)
            {
                int scrollAmount = relativeY - (panelContent.Height / 3);
                panelContent.AutoScrollPosition = new Point(0, scrollAmount);
            }
        }

        private void HideKeyboard()
        {
            keyboardPanel.Visible = false;
            if (currentFocusedTextBox != null)
            {
                currentFocusedTextBox.Parent.Focus();
            }
            currentFocusedTextBox = null;
            this.ActiveControl = null;
        }

        private void AppendText(string text)
        {
            if (currentFocusedTextBox != null)
            {
                if (currentFocusedTextBox == txtContactNumber)
                {
                    if (!char.IsDigit(text[0]))
                        return;

                    string currentText = txtContactNumber.Text;

                    if (currentText == "Mobile Number (09XXXXXXXXX)")
                        currentText = "";

                    currentText = currentText.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
                    if (currentText.Length >= 11)
                        return;
                }

                string currentTextBoxText = currentFocusedTextBox.Text;
                if (currentFocusedTextBox.ForeColor == Color.Gray &&
                    ((currentFocusedTextBox == txtCustomerName && currentTextBoxText == "") ||
                     (currentFocusedTextBox == txtContactNumber && currentTextBoxText == "Mobile Number (09XXXXXXXXX)")))
                {
                    currentTextBoxText = "";
                }

                int selectionStart = currentFocusedTextBox.SelectionStart;
                currentFocusedTextBox.Text = currentTextBoxText.Insert(selectionStart, text);
                currentFocusedTextBox.SelectionStart = selectionStart + text.Length;
                currentFocusedTextBox.ForeColor = Color.Black;
                currentFocusedTextBox.Focus();
            }
        }

        private void Backspace()
        {
            if (currentFocusedTextBox != null && currentFocusedTextBox.Text.Length > 0)
            {
                if (currentFocusedTextBox.ForeColor == Color.Gray)
                {
                    currentFocusedTextBox.Text = "";
                    currentFocusedTextBox.ForeColor = Color.Black;
                    return;
                }

                int selectionStart = currentFocusedTextBox.SelectionStart;
                if (selectionStart > 0)
                {
                    currentFocusedTextBox.Text = currentFocusedTextBox.Text.Remove(selectionStart - 1, 1);
                    currentFocusedTextBox.SelectionStart = selectionStart - 1;
                    currentFocusedTextBox.Focus();
                }
            }
        }

        private void EnableTouchScroll(Control control)
        {
            control.MouseDown += (s, ev) => { isDragging = true; dragStartPoint = ev.Location; };
            control.MouseMove += (s, ev) =>
            {
                if (isDragging && control is Panel p)
                    p.AutoScrollPosition = new Point(-p.AutoScrollPosition.X, -p.AutoScrollPosition.Y - (ev.Y - dragStartPoint.Y));
            };
            control.MouseUp += (s, ev) => isDragging = false;
        }

        private void BuildBottomButtons()
        {
            Panel panelButtons = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                Padding = new Padding(10, 5, 10, 5)
            };
            this.Controls.Add(panelButtons);

            TableLayoutPanel tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                Padding = new Padding(0)
            };
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34F));
            tlp.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33F));
            panelButtons.Controls.Add(tlp);

            btnRefresh = new Button
            {
                Text = "Refresh",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 12),
                BackColor = Color.LightBlue,
                FlatStyle = FlatStyle.Flat
            };
            btnSubmit = new Button
            {
                Text = "Submit",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.LightGreen,
                FlatStyle = FlatStyle.Flat
            };
            btnClear = new Button
            {
                Text = "Clear",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.LightCoral,
                FlatStyle = FlatStyle.Flat
            };

            btnRefresh.Click += BtnRefresh_Click;
            btnSubmit.Click += BtnSubmit_Click;
            btnClear.Click += BtnClear_Click;

            tlp.Controls.Add(btnRefresh, 0, 0);
            tlp.Controls.Add(btnSubmit, 1, 0);
            tlp.Controls.Add(btnClear, 2, 0);

            _panelConfirm = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                Visible = false,
                Padding = new Padding(10, 5, 10, 5)
            };
            this.Controls.Add(_panelConfirm);

            TableLayoutPanel tlpConfirm = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Padding = new Padding(0)
            };
            tlpConfirm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpConfirm.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            btnConfirm = new Button
            {
                Text = "Confirm",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.LightGreen,
                FlatStyle = FlatStyle.Flat
            };
            btnCancel = new Button
            {
                Text = "Cancel",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                BackColor = Color.LightCoral,
                FlatStyle = FlatStyle.Flat
            };
            btnConfirm.Click += BtnConfirm_Click;
            btnCancel.Click += BtnCancel_Click;

            tlpConfirm.Controls.Add(btnConfirm, 0, 0);
            tlpConfirm.Controls.Add(btnCancel, 1, 0);

            _panelConfirm.Controls.Add(tlpConfirm);
        }

        private async void BtnRefresh_Click(object sender, EventArgs e)
        {
            ShowLoadingIndicator(true);
            await Task.Run(() => RefreshAllData());
            ShowLoadingIndicator(false);
            MessageBox.Show("Menu items refreshed!", "Refresh", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void RefreshAllData()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(RefreshAllData));
                return;
            }

            LoadServices();
            LoadAddons();
            LoadPackages();
            LoadChairs();
            ClearSelections();
        }

        private void AddTextboxSection(TableLayoutPanel tlp, string labelText, out TextBox txtBox, string keyboardType = "alphabetic", string placeholder = "")
        {
            Label lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                Margin = new Padding(0, 15, 0, 5),
                AutoSize = true
            };
            tlp.Controls.Add(lbl);

            TextBox tempTextBox = new TextBox
            {
                Font = new Font("Segoe UI", 14),
                Dock = DockStyle.Fill,
                Height = 40,
                Margin = new Padding(0, 0, 0, 10),
                ForeColor = Color.Gray,
                Cursor = Cursors.Hand,
                ReadOnly = false
            };

            if (!string.IsNullOrEmpty(placeholder))
            {
                tempTextBox.Text = placeholder;

                EventHandler enterHandler = null;
                EventHandler leaveHandler = null;

                enterHandler = (s, ev) => {
                    if (tempTextBox.Text == placeholder)
                    {
                        tempTextBox.Text = "";
                        tempTextBox.ForeColor = Color.Black;
                    }
                };

                leaveHandler = (s, ev) => {
                    if (string.IsNullOrWhiteSpace(tempTextBox.Text))
                    {
                        tempTextBox.Text = placeholder;
                        tempTextBox.ForeColor = Color.Gray;
                    }
                };

                tempTextBox.Enter += enterHandler;
                tempTextBox.Leave += leaveHandler;
            }

            tempTextBox.KeyPress += (s, ev) => {
                ev.Handled = true;
            };

            tempTextBox.ShortcutsEnabled = false;

            tempTextBox.Click += (s, ev) => {
                if (tempTextBox.ForeColor == Color.Gray && !string.IsNullOrEmpty(placeholder) && tempTextBox.Text == placeholder)
                {
                    tempTextBox.Text = "";
                    tempTextBox.ForeColor = Color.Black;
                }

                if (keyboardType == "numeric")
                {
                    ShowNumericKeyboard(tempTextBox);
                }
                else
                {
                    ShowAlphabeticKeyboard(tempTextBox);
                }
            };

            tempTextBox.GotFocus += (s, ev) => {
                if (!keyboardPanel.Visible)
                {
                    if (tempTextBox.ForeColor == Color.Gray && !string.IsNullOrEmpty(placeholder) && tempTextBox.Text == placeholder)
                    {
                        tempTextBox.Text = "";
                        tempTextBox.ForeColor = Color.Black;
                    }

                    if (keyboardType == "numeric")
                    {
                        ShowNumericKeyboard(tempTextBox);
                    }
                    else
                    {
                        ShowAlphabeticKeyboard(tempTextBox);
                    }
                }
            };

            tlp.Controls.Add(tempTextBox);

            Panel line = new Panel
            {
                Height = 1,
                BackColor = Color.Gray,
                Dock = DockStyle.Top,
                Margin = new Padding(0, 5, 0, 15)
            };
            tlp.Controls.Add(line);

            txtBox = tempTextBox;
        }

        private void AddSection(TableLayoutPanel tlp, string title, out FlowLayoutPanel flp)
        {
            Label lbl = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 18, FontStyle.Bold),
                Margin = new Padding(0, 15, 0, 8),
                AutoSize = true
            };
            tlp.Controls.Add(lbl);

            flp = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.TopDown,
                AutoSize = true,
                WrapContents = false,
                Margin = new Padding(0, 0, 0, 10)
            };
            tlp.Controls.Add(flp);
        }

        private void BtnSubmit_Click(object sender, EventArgs e) => ShowConfirmPanel(true);

        private void BtnClear_Click(object sender, EventArgs e)
        {
            txtCustomerName.Text = "";
            txtCustomerName.ForeColor = Color.Black;

            txtContactNumber.Text = "Mobile Number (09XXXXXXXXX)";
            txtContactNumber.ForeColor = Color.Gray;

            ClearSelections();
            ClearChairSelection();
            HideKeyboard();
            this.ActiveControl = null;
        }

        private void BtnCancel_Click(object sender, EventArgs e) => ShowConfirmPanel(false);

        private void ShowConfirmPanel(bool show)
        {
            btnSubmit.Visible = !show;
            btnClear.Visible = !show;
            btnRefresh.Visible = !show;
            if (btnAutoSelect != null) btnAutoSelect.Visible = !show;
            _panelConfirm.Visible = show;
            HideKeyboard();

            if (!show)
            {
                this.ActiveControl = null;
            }
        }

        // MAIN CONFIRM BUTTON CLICK - All validations here
        private void BtnConfirm_Click(object sender, EventArgs e)
        {
            // Validation 1: Customer name
            if (string.IsNullOrWhiteSpace(txtCustomerName.Text) ||
                txtCustomerName.ForeColor == Color.Gray)
            {
                MessageBox.Show("Customer name is required!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ShowAlphabeticKeyboard(txtCustomerName);
                return;
            }

            // Validation 2: Contact number
            if (string.IsNullOrWhiteSpace(txtContactNumber.Text) ||
                txtContactNumber.ForeColor == Color.Gray ||
                txtContactNumber.Text == "Mobile Number (09XXXXXXXXX)")
            {
                MessageBox.Show("Contact number is required!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ShowNumericKeyboard(txtContactNumber);
                return;
            }

            // Validation 3: Contact number format (11 digits starting with 09)
            string cleanContact = txtContactNumber.Text.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
            if (cleanContact.Length != 11 || !cleanContact.StartsWith("09"))
            {
                MessageBox.Show("Please enter a valid Philippine mobile number (11 digits starting with 09).",
                    "Invalid Contact Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ShowNumericKeyboard(txtContactNumber);
                return;
            }

            // Validation 4: At least one service selected
            int? selectedServiceId = GetSelectedServiceId();
            

            // Validation 5: Check for duplicate service/addon (NEW)
            if (HasDuplicateServiceAndAddon(out string duplicateName))
            {
                MessageBox.Show($"You cannot select '{duplicateName}' as both a Service and an Addon.\n\n" +
                               $"Please remove '{duplicateName}' from Addons.",
                               "Duplicate Selection Error",
                               MessageBoxButtons.OK,
                               MessageBoxIcon.Warning);
                return;
            }

            // Validation 6: Chair selection
            int? selectedChairId = GetSelectedChairId();
            if (!selectedChairId.HasValue)
            {
                DialogResult result = MessageBox.Show("No chair selected. Would you like to auto-select the best available chair?",
                    "Auto-Select Chair", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    AutoSelectResult bestChair = FindBestAvailableChair();
                    if (bestChair == null)
                    {
                        MessageBox.Show("No available chairs found. Please select a chair manually.",
                            "No Chairs Available", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    ClearChairSelection();
                    foreach (Control c in flpChairs.Controls)
                    {
                        if (c is RadioButton rb && rb.Tag != null && Convert.ToInt32(rb.Tag) == bestChair.ChairId)
                        {
                            rb.Checked = true;
                            selectedChairId = bestChair.ChairId;
                            ShowAutoSelectSuccessMessage(bestChair.ChairName, bestChair.BarberName, bestChair.TicketCount);
                            break;
                        }
                    }

                    if (!selectedChairId.HasValue)
                    {
                        MessageBox.Show("Failed to auto-select chair. Please select manually.",
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                }
                else
                {
                    MessageBox.Show("Please select a chair!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // Get selected chair display text
            string selectedChairText = GetSelectedRadio(flpChairs);

            // Validation 7: Chair has barber
            string barberName = GetBarberFromChair(selectedChairText);

            if (string.IsNullOrEmpty(barberName) || barberName == "N/A" || barberName == "No Barber")
            {
                DialogResult result = MessageBox.Show("The selected chair has no barber assigned.\n\n" +
                                                    "Do you want to:\n" +
                                                    "• [Yes] Auto-assign the next available barber?\n" +
                                                    "• [No] Let me select a different chair with a barber?",
                                                    "No Barber Assigned",
                                                    MessageBoxButtons.YesNo,
                                                    MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    barberName = AutoAssignBarber(selectedChairId.Value);
                    if (string.IsNullOrEmpty(barberName))
                    {
                        MessageBox.Show("No available barbers found. Please select a different chair with a barber.",
                            "No Barber Available", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    selectedChairText = UpdateChairWithBarber(selectedChairText, barberName);
                }
                else
                {
                    MessageBox.Show("Please select a different chair with an assigned barber.",
                        "Select Different Chair", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }
            else
            {
                // Validation 8: Barber not at limit
                if (IsBarberAtLimit(barberName))
                {
                    MessageBox.Show($"Sorry, {barberName} has reached the maximum of 5 reservations for today. Please select another barber.",
                        "Barber Unavailable", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            // Get other selections
            int? selectedPackageId = GetSelectedPackageId();
            List<int> selectedAddonIds = GetSelectedAddonIds();

            // Calculate total price
            decimal totalPrice = CalculateTotalPrice(selectedServiceId.Value, selectedPackageId, selectedAddonIds);

            // Generate ticket number
            string ticketNumber = GenerateNextTicketNumber();

            // Create reservation print data
            currentReservationPrintData = new ReservationPrintData
            {
                CustomerName = txtCustomerName.Text.Trim(),
                ContactNumber = cleanContact,
                ServiceName = GetServicesDisplayText(),
                ChairName = selectedChairText,
                PackageName = GetSelectedRadio(flpPackages) ?? "N/A",
                Addons = GetAddonsDisplayText(),
                BarberName = barberName,
                TicketNumber = ticketNumber,
                DateTimeNow = DateTime.Now,
                ServicePrice = Database.GetServicePrice(selectedServiceId.Value),
                PackagePrice = selectedPackageId.HasValue ? Database.GetPackagePrice(selectedPackageId.Value) : 0,
                TotalPrice = totalPrice
            };

            // Save to database
            SaveReservation(
                customerName: currentReservationPrintData.CustomerName,
                contactNumber: currentReservationPrintData.ContactNumber,
                serviceId: selectedServiceId.Value,
                addonIds: selectedAddonIds.Count > 0 ? string.Join(",", selectedAddonIds) : null,
                packageId: selectedPackageId,
                chairId: selectedChairId,
                barberName: currentReservationPrintData.BarberName,
                source: "Kiosk",
                ticketNumber: currentReservationPrintData.TicketNumber,
                createdAt: currentReservationPrintData.DateTimeNow,
                totalPrice: totalPrice
            );

            // Print ticket
            PrintTicket(currentReservationPrintData);

            // Show success message
            ShowSuccessMessageWithInstructions(currentReservationPrintData.TicketNumber);

            // Refresh data
            RefreshAllData();
            TryRefreshReservationsControl();
            ClearFormAfterSubmission();
            ShowConfirmPanel(false);
        }

        // DUPLICATE VALIDATION METHODS
        private bool HasDuplicateServiceAndAddon(out string duplicateName)
        {
            duplicateName = string.Empty;

            string selectedService = GetSelectedServiceNameOnly();
            if (string.IsNullOrEmpty(selectedService))
                return false;

            List<string> selectedAddons = GetSelectedAddonNamesOnly();

            foreach (string addon in selectedAddons)
            {
                if (addon.Equals(selectedService, StringComparison.OrdinalIgnoreCase))
                {
                    duplicateName = selectedService;
                    return true;
                }
            }

            return false;
        }

        private string GetSelectedServiceNameOnly()
        {
            foreach (Control c in flpServices.Controls)
            {
                if (c is RadioButton rb && rb.Checked)
                {
                    string displayText = rb.Text;
                    int dashIndex = displayText.IndexOf(" - ₱");
                    if (dashIndex <= 0)
                        dashIndex = displayText.IndexOf(" - ");

                    if (dashIndex > 0)
                        return displayText.Substring(0, dashIndex).Trim();
                    return displayText;
                }
            }
            return string.Empty;
        }

        private List<string> GetSelectedAddonNamesOnly()
        {
            List<string> addonNames = new List<string>();

            foreach (Control c in flpAddons.Controls)
            {
                if (c is CheckBox cb && cb.Checked)
                {
                    string displayText = cb.Text;
                    int dashIndex = displayText.IndexOf(" - ₱");
                    if (dashIndex <= 0)
                        dashIndex = displayText.IndexOf(" - ");

                    if (dashIndex > 0)
                        addonNames.Add(displayText.Substring(0, dashIndex).Trim());
                    else
                        addonNames.Add(displayText);
                }
            }

            return addonNames;
        }

        private void SaveReservation(
            string customerName,
            string contactNumber,
            int serviceId,
            string addonIds,
            int? packageId,
            int? chairId,
            string barberName,
            string source,
            string ticketNumber,
            DateTime createdAt,
            decimal totalPrice)
        {
            Database.AddReservation(
                customerName: customerName,
                contactNumber: contactNumber,
                serviceId: serviceId,
                addonIDs: addonIds,
                packageId: packageId,
                chairId: chairId,
                barberName: barberName,
                source: source,
                ticketNumber: ticketNumber,
                dateCreated: createdAt,
                totalPrice: totalPrice
            );
        }

        private void ShowSuccessMessageWithInstructions(string ticketNumber)
        {
            Form messageBoxForm = new Form()
            {
                Width = 500,
                Height = 230,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                Text = "Reservation Successful",
                StartPosition = FormStartPosition.CenterScreen,
                MaximizeBox = false,
                MinimizeBox = false,
                TopMost = true
            };

            Label messageLabel = new Label()
            {
                Text = $"✅ Reservation successful!\n\n" +
                       $"Ticket Number: {ticketNumber}\n\n" +
                       $"Please give CUSTOMER COPY to cashier after service.",
                Font = new Font("Segoe UI", 11),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                Padding = new Padding(20)
            };

            Button okButton = new Button()
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Dock = DockStyle.Bottom,
                Height = 40,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.LightGreen
            };

            messageBoxForm.Controls.Add(messageLabel);
            messageBoxForm.Controls.Add(okButton);
            messageBoxForm.AcceptButton = okButton;

            Timer closeTimer = new Timer();
            closeTimer.Interval = 5000;
            closeTimer.Tick += (s, ev) =>
            {
                closeTimer.Stop();
                messageBoxForm.Close();
            };
            closeTimer.Start();

            messageBoxForm.ShowDialog();
        }

        private void PrintTicket(ReservationPrintData r)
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

                pd.PrintPage += (s, ev) =>
                {
                    if (currentCopy == 1)
                    {
                        PrintReservationPage(ev, r, 1);
                        currentCopy = 2;
                        ev.HasMorePages = true;
                    }
                    else
                    {
                        PrintReservationPage(ev, r, 2);
                        currentCopy = 1;
                        ev.HasMorePages = false;
                    }
                };

                pd.Print();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Print error: {ex.Message}", "Print Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void PrintReservationPage(PrintPageEventArgs e, ReservationPrintData r, int copyNumber = 1)
        {
            float paperWidthMM = 57f;
            float marginMM = 1f;
            float usableWidthMM = paperWidthMM - (marginMM * 2);

            float dpi = 203f;
            float mmPerInch = 25.4f;

            float marginPixels = marginMM * dpi / mmPerInch;
            float x = marginPixels;
            float y = marginPixels;

            Font fontHeader = new Font("Courier New", 10, FontStyle.Bold);
            Font fontNormal = new Font("Courier New", 8, FontStyle.Regular);
            Font fontBold = new Font("Courier New", 9, FontStyle.Bold);
            Font fontFooter = new Font("Courier New", 8, FontStyle.Bold);

            int maxCharsPerLine = 26;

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

                                if (takeLength < remainingWord.Length)
                                {
                                    int lastDash = segment.LastIndexOf('-');
                                    int lastSlash = segment.LastIndexOf('/');
                                    int lastSpace = segment.LastIndexOf(' ');
                                    int bestBreak = Math.Max(lastDash, Math.Max(lastSlash, lastSpace));

                                    if (bestBreak > 0 && bestBreak > takeLength / 2)
                                    {
                                        takeLength = bestBreak + 1;
                                        segment = remainingWord.Substring(0, takeLength);
                                    }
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

        private void ClearFormAfterSubmission()
        {
            txtCustomerName.Text = "";
            txtCustomerName.ForeColor = Color.Black;

            txtContactNumber.Text = "Mobile Number (09XXXXXXXXX)";
            txtContactNumber.ForeColor = Color.Gray;

            ClearSelections();
            ClearChairSelection();
            HideKeyboard();
            this.ActiveControl = null;
        }

        private string AutoAssignBarber(int chairId)
        {
            try
            {
                var barberCounts = Database.GetAllBarberReservationCounts(DateTime.Now);
                var barbers = Database.LoadBarbers();

                if (barbers.Count == 0)
                    return null;

                var availableBarbers = barbers
                    .Where(b => {
                        string barberName = b["BarberName"].ToString();
                        int count = barberCounts.ContainsKey(barberName) ? barberCounts[barberName] : 0;
                        return count < 5;
                    })
                    .OrderBy(b => {
                        string barberName = b["BarberName"].ToString();
                        return barberCounts.ContainsKey(barberName) ? barberCounts[barberName] : 0;
                    })
                    .ToList();

                if (availableBarbers.Count == 0)
                    return null;

                return availableBarbers.First()["BarberName"].ToString();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error auto-assigning barber: {ex.Message}");
                return null;
            }
        }

        private string UpdateChairWithBarber(string originalChairText, string barberName)
        {
            string chairName = originalChairText;
            if (originalChairText.Contains("–"))
            {
                chairName = originalChairText.Split('–')[0].Trim();
            }
            else
            {
                if (chairName.Contains("["))
                {
                    chairName = chairName.Substring(0, chairName.IndexOf("[")).Trim();
                }
            }

            return $"{chairName} – {barberName}";
        }

        private int? GetSelectedServiceId()
        {
            foreach (Control c in flpServices.Controls)
            {
                if (c is RadioButton rb && rb.Checked)
                {
                    if (rb.Tag != null)
                    {
                        return Convert.ToInt32(rb.Tag);
                    }
                    else if (serviceIdMap.ContainsKey(rb.Text))
                    {
                        return serviceIdMap[rb.Text];
                    }
                }
            }
            return null;
        }

        private int? GetSelectedPackageId()
        {
            string selected = GetSelectedRadio(flpPackages);
            if (!string.IsNullOrEmpty(selected) && packageIdMap.ContainsKey(selected))
                return packageIdMap[selected];
            return null;
        }

        private int? GetSelectedChairId()
        {
            string selected = GetSelectedRadio(flpChairs);
            if (!string.IsNullOrEmpty(selected) && chairIdMap.ContainsKey(selected))
                return chairIdMap[selected];
            return null;
        }

        private List<int> GetSelectedAddonIds()
        {
            List<int> ids = new List<int>();
            foreach (Control c in flpAddons.Controls)
            {
                if (c is CheckBox cb && cb.Checked)
                {
                    if (addonIdMap.ContainsKey(cb.Text))
                    {
                        ids.Add(addonIdMap[cb.Text]);
                    }
                }
            }
            return ids;
        }

        private string GetBarberFromChair(string chairText)
        {
            if (!string.IsNullOrEmpty(chairText) && chairText.Contains("–"))
            {
                string[] parts = chairText.Split('–');
                if (parts.Length >= 2)
                {
                    return parts[1].Trim();
                }
            }
            return "N/A";
        }

        private string GetServicesDisplayText()
        {
            foreach (Control c in flpServices.Controls)
            {
                if (c is RadioButton rb && rb.Checked)
                {
                    string displayText = rb.Text;
                    string serviceName = displayText;

                    int dashIndex = displayText.IndexOf(" - ₱");
                    if (dashIndex > 0)
                    {
                        serviceName = displayText.Substring(0, dashIndex).Trim();
                    }
                    else
                    {
                        dashIndex = displayText.IndexOf(" - ");
                        if (dashIndex > 0)
                        {
                            serviceName = displayText.Substring(0, dashIndex).Trim();
                        }
                    }

                    return serviceName;
                }
            }
            return "N/A";
        }

        private string GetAddonsDisplayText()
        {
            List<string> addonList = new List<string>();
            foreach (Control c in flpAddons.Controls)
            {
                if (c is CheckBox cb && cb.Checked)
                {
                    string displayText = cb.Text;
                    string addonName = displayText;

                    int dashIndex = displayText.IndexOf(" - ₱");
                    if (dashIndex > 0)
                    {
                        addonName = displayText.Substring(0, dashIndex).Trim();
                    }
                    else
                    {
                        dashIndex = displayText.IndexOf(" - ");
                        if (dashIndex > 0)
                        {
                            addonName = displayText.Substring(0, dashIndex).Trim();
                        }
                    }

                    addonList.Add(addonName);
                }
            }
            if (addonList.Count == 0)
                return "N/A";
            return string.Join(", ", addonList);
        }

        private decimal CalculateTotalPrice(int serviceId, int? packageId, List<int> addonIds)
        {
            decimal total = 0;
            total += Database.GetServicePrice(serviceId);

            if (packageId.HasValue)
            {
                total += Database.GetPackagePrice(packageId.Value);
            }

            if (addonIds.Count > 0)
            {
                string addonIdsString = string.Join(",", addonIds);
                total += Database.GetAddonsPrice(addonIdsString);
            }

            return total;
        }

        private string GetSelectedRadio(FlowLayoutPanel flp)
        {
            foreach (Control c in flp.Controls)
            {
                if (c is RadioButton r && r.Checked)
                {
                    string displayText = r.Text;

                    if (displayText.Contains("(") && displayText.Contains("/5)"))
                    {
                        displayText = displayText.Substring(0, displayText.IndexOf("(")).Trim();
                    }

                    if (displayText.Contains("[FULL]"))
                    {
                        displayText = displayText.Replace("[FULL]", "").Trim();
                    }

                    if (displayText.Contains("[NO BARBER]"))
                    {
                        displayText = displayText.Replace("[NO BARBER]", "").Trim();
                    }

                    if (displayText.Contains("[UNAVAILABLE]"))
                    {
                        displayText = displayText.Replace("[UNAVAILABLE]", "").Trim();
                    }

                    return displayText;
                }
            }
            return null;
        }

        private void ClearSelections()
        {
            foreach (Control c in flpServices.Controls)
                if (c is RadioButton r) r.Checked = false;

            foreach (Control c in flpAddons.Controls)
                if (c is CheckBox cb) cb.Checked = false;

            foreach (Control c in flpPackages.Controls)
                if (c is RadioButton r) r.Checked = false;

            foreach (Control c in flpChairs.Controls)
                if (c is RadioButton r) r.Checked = false;
        }

        private bool IsBarberAtLimit(string barberName)
        {
            if (string.IsNullOrEmpty(barberName) || barberName == "N/A")
                return false;

            return Database.IsBarberAtLimit(barberName, DateTime.Now);
        }

        public void LoadServices()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(LoadServices));
                return;
            }

            flpServices.SuspendLayout();
            flpServices.Controls.Clear();
            serviceIdMap.Clear();

            var services = Database.LoadServices();
            foreach (var service in services)
            {
                int id = Convert.ToInt32(service["ServiceID"]);
                string name = service["ServiceName"].ToString();
                decimal price = Convert.ToDecimal(service["Price"]);
                string displayText = $"{name} - ₱{price:F2}";

                RadioButton rb = new RadioButton
                {
                    Text = displayText,
                    Font = new Font("Segoe UI", 14),
                    AutoSize = true,
                    Tag = id,
                    Margin = new Padding(0, 2, 0, 2)
                };
                flpServices.Controls.Add(rb);

                serviceIdMap[displayText] = id;
                serviceIdMap[name] = id;
            }

            flpServices.ResumeLayout();
        }

        public void LoadAddons()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(LoadAddons));
                return;
            }

            flpAddons.SuspendLayout();
            flpAddons.Controls.Clear();
            addonIdMap.Clear();

            var addons = Database.LoadAddons();
            foreach (var addon in addons)
            {
                int id = Convert.ToInt32(addon["AddOnID"]);
                string name = addon["AddOnName"].ToString();
                decimal price = Convert.ToDecimal(addon["Price"]);
                string displayText = $"{name} - ₱{price:F2}";

                CheckBox cb = new CheckBox
                {
                    Text = displayText,
                    Font = new Font("Segoe UI", 14),
                    AutoSize = true,
                    Tag = price,
                    Margin = new Padding(0, 2, 0, 2)
                };
                flpAddons.Controls.Add(cb);
                addonIdMap[displayText] = id;
            }

            flpAddons.ResumeLayout();
        }

        public void LoadPackages()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(LoadPackages));
                return;
            }

            flpPackages.SuspendLayout();
            flpPackages.Controls.Clear();
            packageIdMap.Clear();

            var packages = Database.LoadPackages();
            foreach (var package in packages)
            {
                int id = Convert.ToInt32(package["PackageID"]);
                string name = package["PackageName"].ToString();
                decimal price = Convert.ToDecimal(package["Price"]);
                string displayText = $"{name} - ₱{price:F2}";

                RadioButton rb = new RadioButton
                {
                    Text = displayText,
                    Font = new Font("Segoe UI", 14),
                    AutoSize = true,
                    Tag = price,
                    Margin = new Padding(0, 2, 0, 2)
                };
                flpPackages.Controls.Add(rb);
                packageIdMap[displayText] = id;
            }

            flpPackages.ResumeLayout();
        }

        public void LoadChairs()
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(LoadChairs));
                return;
            }

            flpChairs.SuspendLayout();
            flpChairs.Controls.Clear();
            chairIdMap.Clear();
            barberReservationCounts.Clear();

            var chairs = Database.LoadAvailableChairs(DateTime.Now);

            foreach (var chair in chairs)
            {
                int id = Convert.ToInt32(chair["ChairID"]);
                string chairName = chair["ChairName"]?.ToString() ?? $"Chair {id}";
                string barberName = chair["BarberName"]?.ToString() ?? "N/A";
                bool isAvailable = Convert.ToBoolean(chair["IsAvailable"]);
                int reservationCount = Convert.ToInt32(chair["ReservationCount"]);
                bool isAtLimit = Convert.ToBoolean(chair["IsAtLimit"]);

                if (string.IsNullOrEmpty(barberName) || barberName == "N/A")
                {
                    continue;
                }

                string displayText = $"{chairName} – {barberName}";
                string originalDisplayText = displayText;

                RadioButton rb = new RadioButton
                {
                    Font = new Font("Segoe UI", 14),
                    AutoSize = true,
                    Margin = new Padding(0, 5, 0, 5),
                    Tag = id
                };

                if (!isAvailable)
                {
                    rb.Enabled = false;
                    rb.ForeColor = Color.Gray;
                    rb.Text = $"{displayText} [UNAVAILABLE]";
                    rb.Font = new Font("Segoe UI", 14, FontStyle.Italic);
                }
                else if (isAtLimit)
                {
                    rb.Enabled = false;
                    rb.ForeColor = Color.Gray;
                    rb.Text = $"{displayText} ({reservationCount}/5) [FULL]";
                    rb.Font = new Font("Segoe UI", 14, FontStyle.Italic);
                }
                else
                {
                    rb.Enabled = true;
                    rb.ForeColor = Color.Black;
                    rb.Text = $"{displayText} ({reservationCount}/5)";
                    rb.Font = new Font("Segoe UI", 14);
                }

                flpChairs.Controls.Add(rb);
                chairIdMap[originalDisplayText] = id;
                barberReservationCounts[barberName] = reservationCount;
            }

            flpChairs.ResumeLayout();
        }

        private string GenerateNextTicketNumber()
        {
            try
            {
                string ticket = Database.GenerateNextTicketNumber();
                Console.WriteLine($"DEBUG: Kiosk generated ticket: {ticket} at {DateTime.Now:HH:mm:ss.fff}");
                return ticket;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error generating ticket number in kiosk: {ex.Message}");
                return $"T{DateTime.Now:yyMMddHHmmss}";
            }
        }

        private void TryRefreshReservationsControl()
        {
            if (reservationsControl == null) return;
            try
            {
                MethodInfo mi = reservationsControl.GetType().GetMethod("LoadReservations", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                mi?.Invoke(reservationsControl, null);
            }
            catch { }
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
    }
}