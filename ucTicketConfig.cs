using System;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucTicketConfig : UserControl
    {
        // Controls - Queue controls removed
        private TextBox txtTicketPrefix, txtTicketStart;
        private Button btnSave, btnReset;
        private Label lblInfo;
        private Panel panelInfo;
        private Label lblTicketExample; // Queue example removed

        public ucTicketConfig()
        {
            // Remove the InitializeComponent() call since it doesn't exist
            BuildCompactLayout();

            // Load configuration after controls are built
            LoadCurrentConfig();

            // Wire up the Load event
            this.Load += ucTicketConfig_Load;
        }

        private void ucTicketConfig_Load(object sender, EventArgs e)
        {
            // Optional: Any additional load-time initialization
            UpdateExamples(null, EventArgs.Empty);
        }

        private void BuildCompactLayout()
        {
            this.SuspendLayout();
            this.BackColor = Color.White;
            this.Dock = DockStyle.Fill;
            this.Padding = new Padding(20);

            // Main container with vertical flow
            FlowLayoutPanel mainFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(10)
            };

            // Header - Updated text
            Label lblHeader = new Label
            {
                Text = "🎫 Ticket Configuration",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(0, 100, 0), // Dark Green
                TextAlign = ContentAlignment.MiddleLeft,
                Width = 600,
                Height = 40,
                Margin = new Padding(0, 0, 0, 10)
            };
            mainFlow.Controls.Add(lblHeader);

            // Information Panel - Updated text
            panelInfo = new Panel
            {
                BackColor = Color.FromArgb(240, 248, 255),
                BorderStyle = BorderStyle.FixedSingle,
                Height = 60,
                Width = 600,
                Margin = new Padding(0, 0, 0, 15),
                Padding = new Padding(10)
            };

            lblInfo = new Label
            {
                Text = "Configure ticket number format for new reservations",
                Font = new Font("Segoe UI", 9),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };
            panelInfo.Controls.Add(lblInfo);
            mainFlow.Controls.Add(panelInfo);

            // ===== TICKET SECTION =====
            AddSectionHeader(mainFlow, "📋 Ticket Numbers");

            // Create ticket controls only
            txtTicketPrefix = new TextBox();
            txtTicketStart = new TextBox();

            // Ticket Prefix
            AddLabelAndTextBox(mainFlow, "Prefix:", "YY-", txtTicketPrefix, 100, 3);
            AddHelpText(mainFlow, "Max 3 characters. Use 'YY' for current year (e.g., '24-')");

            // Ticket Start Number
            AddLabelAndTextBox(mainFlow, "Start #:", "0001", txtTicketStart, 100, 4);
            AddHelpText(mainFlow, "4 digits (0001-9999). Will increment automatically");

            // Live Example
            lblTicketExample = new Label
            {
                Text = "Example: ",
                Font = new Font("Segoe UI", 9, FontStyle.Italic),
                ForeColor = Color.Gray,
                Margin = new Padding(90, 0, 0, 15),
                Height = 20
            };
            mainFlow.Controls.Add(lblTicketExample);

            // Test Ticket Button
            Button btnTestTicket = new Button
            {
                Text = "🔍 Test Ticket Format",
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(70, 130, 180), // Steel Blue
                ForeColor = Color.White,
                Width = 150,
                Height = 30,
                Margin = new Padding(0, 0, 0, 20),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat
            };
            btnTestTicket.FlatAppearance.BorderSize = 0;
            btnTestTicket.Click += BtnTestTicket_Click;
            mainFlow.Controls.Add(btnTestTicket);

            // Separator - Removed since no queue section

            // ===== BUTTONS =====
            FlowLayoutPanel buttonPanel = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                Height = 40,
                Width = 600,
                Margin = new Padding(0, 20, 0, 0)
            };

            // Reset Button
            btnReset = new Button
            {
                Text = "🔄 Reset to Defaults",
                Font = new Font("Segoe UI", 10),
                BackColor = Color.FromArgb(220, 20, 60), // Crimson
                ForeColor = Color.White,
                Width = 150,
                Height = 38,
                Margin = new Padding(0, 0, 15, 0),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat
            };
            btnReset.FlatAppearance.BorderSize = 0;
            btnReset.Click += BtnReset_Click;

            // Save Button
            btnSave = new Button
            {
                Text = "💾 Save Configuration",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                BackColor = Color.FromArgb(60, 179, 113), // Medium Sea Green
                ForeColor = Color.White,
                Width = 150,
                Height = 38,
                Margin = new Padding(0, 0, 15, 0),
                Cursor = Cursors.Hand,
                FlatStyle = FlatStyle.Flat
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            buttonPanel.Controls.Add(btnReset);
            buttonPanel.Controls.Add(btnSave);
            mainFlow.Controls.Add(buttonPanel);

            // Real-time preview update - Queue controls removed
            txtTicketPrefix.TextChanged += UpdateExamples;
            txtTicketStart.TextChanged += UpdateExamples;

            this.Controls.Add(mainFlow);
            this.ResumeLayout(false);
        }

        private void AddSectionHeader(FlowLayoutPanel panel, string text)
        {
            Label lbl = new Label
            {
                Text = text,
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 25, 112), // Midnight Blue
                Margin = new Padding(0, 10, 0, 10),
                Width = 400,
                Height = 30
            };
            panel.Controls.Add(lbl);
        }

        private void AddLabelAndTextBox(FlowLayoutPanel panel, string labelText, string placeholder,
                                       TextBox textBox, int textBoxWidth, int maxLength = 0)
        {
            FlowLayoutPanel row = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.LeftToRight,
                Height = 35,
                Width = 450,
                Margin = new Padding(0, 0, 0, 5)
            };

            Label lbl = new Label
            {
                Text = labelText,
                Font = new Font("Segoe UI", 10),
                TextAlign = ContentAlignment.MiddleRight,
                Width = 80,
                Height = 30,
                Margin = new Padding(0, 0, 10, 0)
            };

            textBox.Font = new Font("Segoe UI", 10);
            textBox.Width = textBoxWidth;
            textBox.Height = 30;
            textBox.BackColor = Color.White;
            textBox.BorderStyle = BorderStyle.FixedSingle;
            textBox.MaxLength = maxLength;

            // Set placeholder text
            if (!string.IsNullOrEmpty(placeholder))
            {
                textBox.Text = placeholder;
                textBox.ForeColor = Color.Gray;

                textBox.Enter += (s, e) =>
                {
                    if (textBox.Text == placeholder)
                    {
                        textBox.Text = "";
                        textBox.ForeColor = Color.Black;
                    }
                };

                textBox.Leave += (s, e) =>
                {
                    if (string.IsNullOrWhiteSpace(textBox.Text))
                    {
                        textBox.Text = placeholder;
                        textBox.ForeColor = Color.Gray;
                    }
                };
            }

            // Add input validation
            if (textBox == txtTicketPrefix)
            {
                textBox.KeyPress += (s, e) =>
                {
                    // Allow letters, numbers, and dash for prefixes
                    if (!char.IsLetterOrDigit(e.KeyChar) && e.KeyChar != '-' && !char.IsControl(e.KeyChar))
                    {
                        e.Handled = true;
                    }
                };
            }

            if (textBox == txtTicketStart)
            {
                textBox.KeyPress += (s, e) =>
                {
                    // Allow digits only
                    if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
                    {
                        e.Handled = true;
                    }
                };

                // Format on leave
                textBox.Leave += (s, e) =>
                {
                    FormatNumberField(textBox, maxLength);
                };
            }

            row.Controls.Add(lbl);
            row.Controls.Add(textBox);
            panel.Controls.Add(row);
        }

        private void FormatNumberField(TextBox textBox, int requiredLength)
        {
            if (string.IsNullOrWhiteSpace(textBox.Text)) return;

            if (int.TryParse(textBox.Text, out int number))
            {
                // Ensure positive number
                if (number < 1)
                {
                    textBox.Text = "1".PadLeft(requiredLength, '0');
                }
                else
                {
                    // Ensure correct length
                    textBox.Text = number.ToString().PadLeft(requiredLength, '0');
                }
            }
        }

        private void AddHelpText(FlowLayoutPanel panel, string text)
        {
            Label lbl = new Label
            {
                Text = "💡 " + text,
                Font = new Font("Segoe UI", 9),
                ForeColor = Color.FromArgb(105, 105, 105), // Dim Gray
                Margin = new Padding(90, 0, 0, 5),
                Width = 350,
                Height = 30
            };
            panel.Controls.Add(lbl);
        }

        private void AddSeparator(FlowLayoutPanel panel)
        {
            Panel separator = new Panel
            {
                Height = 1,
                Width = 580,
                BackColor = Color.FromArgb(220, 220, 220),
                Margin = new Padding(0, 10, 0, 10)
            };
            panel.Controls.Add(separator);
        }

        private void LoadCurrentConfig()
        {
            try
            {
                // Initialize ConfigurationManager
                ConfigurationManager.Initialize();

                // Load from ConfigurationManager - Queue configs removed
                txtTicketPrefix.Text = ConfigurationManager.GetTicketNumberPrefix();
                txtTicketStart.Text = ConfigurationManager.GetTicketNumberStart();

                // Ensure correct formatting
                FormatNumberField(txtTicketStart, 4);

                UpdateExamples(null, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                ShowMessage($"Error loading configuration: {ex.Message}", Color.Red);
            }
        }

        private void UpdateExamples(object sender, EventArgs e)
        {
            try
            {
                // Ticket example only
                string ticketPrefix = txtTicketPrefix.Text.Replace("YY", DateTime.Now.ToString("yy"));
                string ticketNum = txtTicketStart.Text.PadLeft(4, '0');
                lblTicketExample.Text = $"Example Ticket: {ticketPrefix}{ticketNum}";
            }
            catch
            {
                // Ignore errors in preview
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (ValidateInput())
            {
                SaveConfiguration();
            }
        }

        private bool ValidateInput()
        {
            // Validate Ticket Prefix
            if (txtTicketPrefix.Text.Length > 3)
            {
                ShowMessage("❌ Ticket prefix must be 3 characters maximum", Color.Red);
                txtTicketPrefix.Focus();
                return false;
            }

            // Validate Ticket Start
            if (!IsValidNumber(txtTicketStart.Text, 4))
            {
                ShowMessage("❌ Ticket start must be 4 digits (0001-9999)", Color.Red);
                txtTicketStart.Focus();
                return false;
            }

            return true;
        }

        private bool IsValidNumber(string text, int requiredDigits)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // Check if it's all digits
            foreach (char c in text)
            {
                if (!char.IsDigit(c))
                    return false;
            }

            // Check if it's a valid number
            if (!int.TryParse(text, out int number) || number <= 0)
                return false;

            // Check max value based on digit count
            int maxValue = (int)Math.Pow(10, requiredDigits) - 1;
            if (number > maxValue)
                return false;

            return true;
        }

        private void SaveConfiguration()
        {
            try
            {
                // Format numbers
                FormatNumberField(txtTicketStart, 4);

                // Save using ConfigurationManager - Queue configs removed
                ConfigurationManager.SetConfigValue("TicketNumberPrefix", txtTicketPrefix.Text.Trim(),
                    "Ticket number prefix (YY for year)");
                ConfigurationManager.SetConfigValue("TicketNumberStart", txtTicketStart.Text,
                    "Starting ticket number");

                // Clear cache to force reload
                ConfigurationManager.ClearCache();

                ShowMessage("✅ Configuration saved successfully! Changes will apply to new reservations.",
                    Color.FromArgb(0, 128, 0)); // Green

                // Update Database class (if needed)
                UpdateDatabaseConfig();
            }
            catch (Exception ex)
            {
                ShowMessage($"❌ Error saving configuration: {ex.Message}", Color.Red);
            }
        }

        private void UpdateDatabaseConfig()
        {
            // If Database class needs to reload config, do it here
            // This ensures consistency across the application
            try
            {
                // Clear any cached ticket/queue settings in Database class
                // (if you have caching mechanism in Database class)
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Could not update Database config: {ex.Message}");
            }
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Reset configuration to default values?\n\n" +
                "Default Settings:\n" +
                "• Ticket: YY-0001\n\n" + // Queue removed
                "This will affect new reservations only.",
                "Reset Configuration",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2);

            if (result == DialogResult.Yes)
            {
                txtTicketPrefix.Text = "YY-";
                txtTicketStart.Text = "0001";

                UpdateExamples(null, EventArgs.Empty);
                SaveConfiguration();
            }
        }

        private void BtnTestTicket_Click(object sender, EventArgs e)
        {
            if (ValidateInput())
            {
                string testTicket = ConfigurationManager.GenerateNextTicketNumber();
                MessageBox.Show($"Test Ticket Number:\n\n{testTicket}\n\n" +
                    "This simulates what the next reservation would receive.",
                    "Test Ticket Format",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void ShowMessage(string message, Color color)
        {
            lblInfo.Text = message;
            lblInfo.ForeColor = color;
            panelInfo.BackColor = Color.FromArgb(
                Math.Min(255, color.R + 100),
                Math.Min(255, color.G + 100),
                Math.Min(255, color.B + 100));

            // Auto-clear message after 3 seconds
            var timer = new Timer { Interval = 3000 };
            timer.Tick += (s, e) =>
            {
                lblInfo.Text = "Configure ticket number format for new reservations";
                lblInfo.ForeColor = Color.Black;
                panelInfo.BackColor = Color.FromArgb(240, 248, 255);
                timer.Stop();
                timer.Dispose();
            };
            timer.Start();
        }
    }
}