using System;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucPrinterConfig : UserControl
    {
        private ComboBox cmbPrinters;
        private NumericUpDown nudCopies;
        private Button btnSave, btnTest, btnRefresh, btnReset;
        private Label lblStatus, lblCurrentPrinter;
        private Panel pnlAdvanced;
        private CheckBox chkShowAdvanced;
        private ToolTip toolTip;
        private Label lblPaperWidthInfo;

        public ucPrinterConfig()
        {
            InitializeMyComponent();
            BuildLayout();
            LoadPrinters();
            LoadCurrentSettings();
        }

        private void ucPrinterConfig_Load(object sender, EventArgs e)
        {
            // Additional initialization if needed
        }

        private void InitializeMyComponent()
        {
            this.SuspendLayout();
            this.Name = "ucPrinterConfig";
            this.Size = new Size(800, 600);
            this.ResumeLayout(false);
        }

        private void BuildLayout()
        {
            this.BackColor = Color.White;
            this.Padding = new Padding(20);

            // Tooltip
            toolTip = new ToolTip();
            toolTip.AutoPopDelay = 5000;
            toolTip.InitialDelay = 1000;
            toolTip.ReshowDelay = 500;
            toolTip.ShowAlways = true;

            // Title
            var lblTitle = new Label
            {
                Text = "🖨️ Printer Configuration",
                Font = new Font("Segoe UI", 24, FontStyle.Bold),
                ForeColor = Color.DarkRed,
                AutoSize = true,
                Location = new Point(20, 20)
            };
            this.Controls.Add(lblTitle);

            // Current Printer Label
            lblCurrentPrinter = new Label
            {
                Text = "Current Printer: " + PrinterManager.GetPrinterStatus(),
                Font = new Font("Segoe UI", 14),
                AutoSize = true,
                Location = new Point(20, 80)
            };
            this.Controls.Add(lblCurrentPrinter);

            // Available Printers Label
            var lblAvailable = new Label
            {
                Text = "Select Printer:",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(20, 120)
            };
            this.Controls.Add(lblAvailable);

            // Printer ComboBox with AutoComplete
            cmbPrinters = new ComboBox
            {
                Font = new Font("Segoe UI", 12),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 450,
                Location = new Point(20, 150),
                Sorted = true
            };
            cmbPrinters.SelectedIndexChanged += (s, e) => UpdatePrinterInfo();
            toolTip.SetToolTip(cmbPrinters, "Select the printer for receipts and tickets");
            this.Controls.Add(cmbPrinters);

            // Advanced Settings Toggle
            chkShowAdvanced = new CheckBox
            {
                Text = "Show Advanced Settings",
                Font = new Font("Segoe UI", 11),
                AutoSize = true,
                Location = new Point(20, 190),
                Checked = false
            };
            chkShowAdvanced.CheckedChanged += (s, e) => ToggleAdvancedSettings();
            this.Controls.Add(chkShowAdvanced);

            // Advanced Settings Panel (initially hidden)
            pnlAdvanced = new Panel
            {
                Location = new Point(20, 220),
                Size = new Size(450, 60),
                Visible = false,
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(10)
            };

            // Copies Setting
            var lblCopies = new Label
            {
                Text = "Copies:",
                Font = new Font("Segoe UI", 11),
                AutoSize = true,
                Location = new Point(10, 10)
            };
            pnlAdvanced.Controls.Add(lblCopies);

            nudCopies = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 5,
                Value = 1,
                Width = 70,
                Location = new Point(80, 8),
                Font = new Font("Segoe UI", 11)
            };
            toolTip.SetToolTip(nudCopies, "Number of copies to print (1-5)");
            pnlAdvanced.Controls.Add(nudCopies);

            // Paper Width Information (read-only)
            var lblWidth = new Label
            {
                Text = "Paper Width:",
                Font = new Font("Segoe UI", 11),
                AutoSize = true,
                Location = new Point(180, 10)
            };
            pnlAdvanced.Controls.Add(lblWidth);

            lblPaperWidthInfo = new Label
            {
                Text = "57mm (POS Thermal Paper)",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.DarkGreen,
                AutoSize = true,
                Location = new Point(280, 10)
            };
            pnlAdvanced.Controls.Add(lblPaperWidthInfo);

            this.Controls.Add(pnlAdvanced);

            // Buttons Panel
            var panelButtons = new Panel
            {
                Location = new Point(20, chkShowAdvanced.Checked ? 300 : 220),
                Size = new Size(500, 45)
            };
            panelButtons.Tag = "buttonsPanel"; // For dynamic repositioning
            this.Controls.Add(panelButtons);

            // Save Button
            btnSave = new Button
            {
                Text = "💾 Save",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.Green,
                ForeColor = Color.White,
                Size = new Size(100, 40),
                Location = new Point(0, 0),
                FlatStyle = FlatStyle.Flat
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;
            toolTip.SetToolTip(btnSave, "Save printer settings");
            panelButtons.Controls.Add(btnSave);

            // Test Button
            btnTest = new Button
            {
                Text = "🖨️ Test",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.Blue,
                ForeColor = Color.White,
                Size = new Size(100, 40),
                Location = new Point(110, 0),
                FlatStyle = FlatStyle.Flat
            };
            btnTest.FlatAppearance.BorderSize = 0;
            btnTest.Click += BtnTest_Click;
            toolTip.SetToolTip(btnTest, "Send test print to selected printer");
            panelButtons.Controls.Add(btnTest);

            // Refresh Button
            btnRefresh = new Button
            {
                Text = "🔄 Refresh",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.Orange,
                ForeColor = Color.White,
                Size = new Size(100, 40),
                Location = new Point(220, 0),
                FlatStyle = FlatStyle.Flat
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += BtnRefresh_Click;
            toolTip.SetToolTip(btnRefresh, "Refresh printer list");
            panelButtons.Controls.Add(btnRefresh);

            // Reset Button
            btnReset = new Button
            {
                Text = "🔄 Default",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                BackColor = Color.Gray,
                ForeColor = Color.White,
                Size = new Size(100, 40),
                Location = new Point(330, 0),
                FlatStyle = FlatStyle.Flat
            };
            btnReset.FlatAppearance.BorderSize = 0;
            btnReset.Click += BtnReset_Click;
            toolTip.SetToolTip(btnReset, "Reset to default printer");
            panelButtons.Controls.Add(btnReset);

            // Status Label
            lblStatus = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 11),
                AutoSize = true,
                Location = new Point(20, panelButtons.Bottom + 20),
                ForeColor = Color.DarkGreen
            };
            this.Controls.Add(lblStatus);

            // Paper Info Note
            var lblPaperNote = new Label
            {
                Text = "📝 Note: POS thermal printers use 57mm paper only. " +
                       "All receipts are formatted for 57mm width.",
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Location = new Point(20, panelButtons.Bottom + 50),
                ForeColor = Color.DarkSlateGray,
                MaximumSize = new Size(450, 0)
            };
            this.Controls.Add(lblPaperNote);

            // Instructions
            var lblInstructions = new Label
            {
                Text = "📋 Instructions:\n" +
                       "1. Select a POS/Receipt printer (recommended)\n" +
                       "2. Click 'Test' to verify printer connection\n" +
                       "3. Adjust number of copies if needed\n" +
                       "4. Click 'Save' to make it default\n" +
                       "5. All receipts will use 57mm paper format",
                Font = new Font("Segoe UI", 10),
                AutoSize = false,
                Size = new Size(450, 130),
                Location = new Point(20, panelButtons.Bottom + 80),
                Padding = new Padding(10),
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(245, 245, 245)
            };
            this.Controls.Add(lblInstructions);

            // Printer Info Label (for showing printer details)
            var lblPrinterInfo = new Label
            {
                Text = "",
                Font = new Font("Segoe UI", 9),
                AutoSize = true,
                Location = new Point(480, 150),
                ForeColor = Color.DarkSlateGray,
                MaximumSize = new Size(300, 100)
            };
            this.Controls.Add(lblPrinterInfo);
        }

        private void LoadPrinters()
        {
            cmbPrinters.Items.Clear();

            var printers = PrinterManager.GetAvailablePrinters();

            if (printers.Count == 0)
            {
                cmbPrinters.Items.Add("No printers found");
                cmbPrinters.Enabled = false;
                btnSave.Enabled = btnTest.Enabled = btnReset.Enabled = false;
                lblStatus.Text = "⚠️ No printers detected on this system";
                lblStatus.ForeColor = Color.Red;
            }
            else
            {
                // Group printers by type
                var posPrinters = printers.Where(p =>
                    p.ToLower().Contains("pos") ||
                    p.ToLower().Contains("receipt") ||
                    p.ToLower().Contains("thermal") ||
                    p.ToLower().Contains("tm-") ||
                    p.ToLower().Contains("star") ||
                    p.ToLower().Contains("bixolon") ||
                    p.ToLower().Contains("epson")).ToList();
                var otherPrinters = printers.Except(posPrinters).ToList();

                // Add POS printers first (recommended)
                if (posPrinters.Count > 0)
                {
                    cmbPrinters.Items.Add("─── POS/Receipt Printers (Recommended) ───");
                    cmbPrinters.Items.AddRange(posPrinters.ToArray());
                }

                // Add other printers
                if (otherPrinters.Count > 0)
                {
                    if (posPrinters.Count > 0)
                        cmbPrinters.Items.Add("─── Other Printers ───");
                    cmbPrinters.Items.AddRange(otherPrinters.ToArray());
                }

                // Select current printer if set
                string currentPrinter = PrinterManager.GetPrinterName();
                if (!string.IsNullOrEmpty(currentPrinter))
                {
                    int index = -1;
                    for (int i = 0; i < cmbPrinters.Items.Count; i++)
                    {
                        string item = cmbPrinters.Items[i].ToString();
                        if (!item.StartsWith("───") && item.Equals(currentPrinter))
                        {
                            index = i;
                            break;
                        }
                    }

                    if (index >= 0)
                    {
                        cmbPrinters.SelectedIndex = index;
                    }
                    else if (cmbPrinters.Items.Count > 0)
                    {
                        // Skip separator items
                        int firstPrinterIndex = 0;
                        while (firstPrinterIndex < cmbPrinters.Items.Count &&
                               cmbPrinters.Items[firstPrinterIndex].ToString().StartsWith("───"))
                        {
                            firstPrinterIndex++;
                        }
                        if (firstPrinterIndex < cmbPrinters.Items.Count)
                        {
                            cmbPrinters.SelectedIndex = firstPrinterIndex;
                        }
                    }
                }

                cmbPrinters.Enabled = true;
                btnSave.Enabled = btnTest.Enabled = btnReset.Enabled = true;
            }

            UpdatePrinterInfo();
        }

        private void LoadCurrentSettings()
        {
            // Load copies
            nudCopies.Value = PrinterManager.GetCopies();

            // Update paper width info
            lblPaperWidthInfo.Text = PrinterManager.GetPaperWidthDescription();
        }

        private void UpdatePrinterInfo()
        {
            lblCurrentPrinter.Text = "Current Printer: " + PrinterManager.GetPrinterStatus();

            if (cmbPrinters.SelectedItem != null &&
                !cmbPrinters.SelectedItem.ToString().StartsWith("───"))
            {
                string selected = cmbPrinters.SelectedItem.ToString();
                bool isAvailable = PrinterManager.IsPrinterAvailable(selected);

                btnTest.BackColor = isAvailable ? Color.Blue : Color.Red;
                btnTest.Text = isAvailable ? "🖨️ Test" : "❌ Unavailable";
                btnTest.Enabled = isAvailable;
                btnSave.Enabled = isAvailable;

                // Update status color based on printer type
                string lowerName = selected.ToLower();
                bool isPosPrinter = lowerName.Contains("pos") ||
                                   lowerName.Contains("receipt") ||
                                   lowerName.Contains("thermal") ||
                                   lowerName.Contains("tm-") ||
                                   lowerName.Contains("star") ||
                                   lowerName.Contains("bixolon") ||
                                   lowerName.Contains("epson");

                if (isPosPrinter)
                {
                    lblStatus.ForeColor = Color.DarkGreen;
                    lblStatus.Text = $"✓ {selected} is a POS thermal printer (recommended)";
                }
                else if (lowerName.Contains("pdf") || lowerName.Contains("microsoft"))
                {
                    lblStatus.ForeColor = Color.Orange;
                    lblStatus.Text = $"⚠ {selected} is a virtual printer (receipt may not format correctly)";
                }
                else
                {
                    lblStatus.ForeColor = Color.Blue;
                    lblStatus.Text = $"ℹ {selected} is a standard printer";
                }
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (cmbPrinters.SelectedItem == null ||
                cmbPrinters.SelectedItem.ToString().StartsWith("───"))
            {
                MessageBox.Show("Please select a printer first!", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedPrinter = cmbPrinters.SelectedItem.ToString();
            int copies = (int)nudCopies.Value;

            // Validate copies
            if (copies < 1 || copies > 5)
            {
                MessageBox.Show("Copies must be between 1 and 5", "Invalid Setting",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Paper width is always 57mm for POS thermal printers
            int paperWidth = 57;

            // Check if this is a POS printer
            string lowerName = selectedPrinter.ToLower();
            bool isPosPrinter = lowerName.Contains("pos") ||
                               lowerName.Contains("receipt") ||
                               lowerName.Contains("thermal") ||
                               lowerName.Contains("tm-") ||
                               lowerName.Contains("star") ||
                               lowerName.Contains("bixolon") ||
                               lowerName.Contains("epson");

            if (!isPosPrinter)
            {
                var result = MessageBox.Show(
                    $"{selectedPrinter} doesn't appear to be a POS thermal printer.\n" +
                    "POS thermal printers are recommended for proper receipt formatting.\n\n" +
                    "Do you want to continue with this printer?",
                    "Non-POS Printer Warning",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result != DialogResult.Yes)
                {
                    return;
                }
            }

            PrinterManager.SavePrinterSettings(selectedPrinter, copies, paperWidth);

            lblStatus.Text = $"✅ Settings saved: {selectedPrinter} (Copies: {copies}, Paper: 57mm)";
            lblStatus.ForeColor = Color.DarkGreen;

            UpdatePrinterInfo();
            RefreshKioskPrinter();
        }

        private void BtnTest_Click(object sender, EventArgs e)
        {
            if (cmbPrinters.SelectedItem == null ||
                cmbPrinters.SelectedItem.ToString().StartsWith("───"))
            {
                MessageBox.Show("Please select a printer first!", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string selectedPrinter = cmbPrinters.SelectedItem.ToString();

            // Temporarily save settings for test
            int copies = (int)nudCopies.Value;

            // Show progress
            var originalText = btnTest.Text;
            btnTest.Text = "⏳ Printing...";
            btnTest.Enabled = false;
            this.Cursor = Cursors.WaitCursor;
            lblStatus.Text = $"Sending test print to {selectedPrinter}...";
            lblStatus.ForeColor = Color.Blue;
            lblStatus.Refresh();

            // Use async to keep UI responsive
            var timer = new System.Windows.Forms.Timer();
            timer.Interval = 100;
            int counter = 0;
            timer.Tick += (s, args) =>
            {
                counter++;
                if (counter > 30) // 3 second timeout
                {
                    timer.Stop();
                    this.Invoke(new Action(() =>
                    {
                        btnTest.Text = originalText;
                        btnTest.Enabled = true;
                        this.Cursor = Cursors.Default;
                        lblStatus.Text = "❌ Test print timeout";
                        lblStatus.ForeColor = Color.Red;
                    }));
                }
            };
            timer.Start();

            // Run test in background
            System.Threading.Tasks.Task.Run(() =>
            {
                // Temporarily update printer name for test
                string originalPrinter = PrinterManager.GetPrinterName();
                try
                {
                    // Save temporary settings
                    PrinterManager.SavePrinterSettings(selectedPrinter, copies, 57);

                    // Run test
                    bool success = PrinterManager.TestPrinter(selectedPrinter);

                    // Restore original settings
                    if (!string.IsNullOrEmpty(originalPrinter))
                    {
                        var settings = PrinterManager.GetPrinterSettings();
                        PrinterManager.SavePrinterSettings(
                            originalPrinter,
                            (int)settings["Copies"],
                            57
                        );
                    }

                    this.Invoke(new Action(() =>
                    {
                        timer.Stop();
                        btnTest.Text = originalText;
                        btnTest.Enabled = true;
                        this.Cursor = Cursors.Default;

                        if (success)
                        {
                            lblStatus.Text = $"✅ Test print sent to {selectedPrinter}";
                            lblStatus.ForeColor = Color.DarkGreen;
                        }
                        else
                        {
                            lblStatus.Text = $"❌ Test print failed for {selectedPrinter}";
                            lblStatus.ForeColor = Color.Red;
                        }
                    }));
                }
                catch (Exception ex)
                {
                    this.Invoke(new Action(() =>
                    {
                        timer.Stop();
                        btnTest.Text = originalText;
                        btnTest.Enabled = true;
                        this.Cursor = Cursors.Default;
                        lblStatus.Text = $"❌ Error: {ex.Message}";
                        lblStatus.ForeColor = Color.Red;
                    }));
                }
            });
        }

        private void BtnRefresh_Click(object sender, EventArgs e)
        {
            LoadPrinters();
            lblStatus.Text = "🔄 Printer list refreshed";
            lblStatus.ForeColor = Color.Blue;
            lblStatus.Refresh();
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Reset to default printer settings?", "Reset Printer",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                PrinterManager.ResetToDefault();
                LoadPrinters();
                LoadCurrentSettings();
                lblStatus.Text = "🔄 Printer settings reset to default";
                lblStatus.ForeColor = Color.Blue;
            }
        }

        private void ToggleAdvancedSettings()
        {
            pnlAdvanced.Visible = chkShowAdvanced.Checked;

            // Move buttons panel down
            var buttonsPanel = this.Controls.OfType<Panel>()
                .FirstOrDefault(p => p.Tag?.ToString() == "buttonsPanel");

            if (buttonsPanel != null)
            {
                buttonsPanel.Location = new Point(20,
                    chkShowAdvanced.Checked ? pnlAdvanced.Bottom + 20 : 220);

                // Update other controls positions
                lblStatus.Location = new Point(20, buttonsPanel.Bottom + 20);

                var paperNote = this.Controls.OfType<Label>()
                    .FirstOrDefault(l => l.Text.Contains("📝 Note:"));
                if (paperNote != null)
                {
                    paperNote.Location = new Point(20, buttonsPanel.Bottom + 50);
                }

                var instructions = this.Controls.OfType<Label>()
                    .FirstOrDefault(l => l.Text.StartsWith("📋 Instructions"));
                if (instructions != null)
                {
                    instructions.Location = new Point(20, buttonsPanel.Bottom + 80);
                }
            }
        }

        private void RefreshKioskPrinter()
        {
            // Notify all open forms that printer settings changed
            foreach (Form form in Application.OpenForms)
            {
                // Update kiosk form specifically
                if (form is frmKiosk kioskForm && !kioskForm.IsDisposed)
                {
                    try
                    {
                        // Try to call a public method if available
                        var method = kioskForm.GetType().GetMethod("UpdatePrinterSettings");
                        method?.Invoke(kioskForm, null);
                    }
                    catch { /* Ignore errors */ }
                }
            }
        }

        // Helper method to check if printer is POS thermal
        private bool IsPosThermalPrinter(string printerName)
        {
            string lowerName = printerName.ToLower();
            return lowerName.Contains("pos") ||
                   lowerName.Contains("receipt") ||
                   lowerName.Contains("thermal") ||
                   lowerName.Contains("tm-") ||
                   lowerName.Contains("star") ||
                   lowerName.Contains("bixolon") ||
                   lowerName.Contains("epson");
        }
    }
}