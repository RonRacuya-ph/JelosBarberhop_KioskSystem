using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucSettings : UserControl
    {
        // Add these fields to ucSettings class
        private GlobalKeyboardHook settingsHook;
        // Dictionary to store button bindings
        private Dictionary<int, Keys> chairBindings;
        private int currentBindingChair = 0; // 0 = not binding

        // Cooldown settings
        private int buttonCooldown = 3; // Default 3 seconds
        private NumericUpDown nudCooldown;
        private Label lblCooldown;
        private Button btnClearCooldowns;

        // UI Elements
        private Panel panelMain;
        private Label lblTitle;
        private Button btnSave;
        private Button btnReset;
        private Button btnDefault;

        // Arrays for chair labels and bind buttons
        private Label[] chairLabels = new Label[8];
        private Button[] bindButtons = new Button[8];
        private Label[] keyLabels = new Label[8];

        public ucSettings()
        {
            InitializeComponent(); // This calls the designer's InitializeComponent
            InitializeCustomUI();
            InitializeSettingsHook();
            LoadBindings();
            LoadCooldownSetting();
        }

        // REMOVE this duplicate InitializeComponent() method!
        // private void InitializeComponent() { ... } 

        private void InitializeCustomUI()
        {
            this.BackColor = Color.FromArgb(240, 240, 240);
            this.Dock = DockStyle.Fill;

            // Main panel
            panelMain = new Panel();
            panelMain.Dock = DockStyle.Fill;
            panelMain.AutoScroll = true;

            // Title
            lblTitle = new Label();
            lblTitle.Text = "Chair Button Settings";
            lblTitle.Font = new Font("Segoe UI", 16, FontStyle.Bold);
            lblTitle.ForeColor = Color.DarkRed;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 20);

            // Instructions
            Label lblInstructions = new Label();
            lblInstructions.Text = "Click 'Bind' next to a chair, then press any key on your keyboard OR press a Pico button (F13-F20) to assign it.";
            lblInstructions.AutoSize = true;
            lblInstructions.Location = new Point(20, 60);
            lblInstructions.ForeColor = Color.DimGray;

            // Create chair bindings section
            int yPos = 100;
            for (int i = 0; i < 8; i++)
            {
                // Chair label
                chairLabels[i] = new Label();
                chairLabels[i].Text = $"Chair {i + 1}:";
                chairLabels[i].Font = new Font("Segoe UI", 12, FontStyle.Regular);
                chairLabels[i].AutoSize = true;
                chairLabels[i].Location = new Point(40, yPos);

                // Key display label
                keyLabels[i] = new Label();
                keyLabels[i].Text = "None";
                keyLabels[i].Font = new Font("Segoe UI", 12, FontStyle.Bold);
                keyLabels[i].AutoSize = true;
                keyLabels[i].Location = new Point(150, yPos);
                keyLabels[i].Width = 150;

                // Bind button
                bindButtons[i] = new Button();
                bindButtons[i].Text = "Bind";
                bindButtons[i].Tag = i + 1; // Store chair number
                bindButtons[i].Size = new Size(80, 30);
                bindButtons[i].Location = new Point(300, yPos - 5);
                bindButtons[i].Font = new Font("Segoe UI", 10, FontStyle.Regular);
                bindButtons[i].BackColor = Color.SteelBlue;
                bindButtons[i].ForeColor = Color.White;
                bindButtons[i].FlatStyle = FlatStyle.Flat;
                bindButtons[i].Click += BindButton_Click;

                yPos += 40;
            }

            // Add cooldown settings section
            yPos += 20;

            // Cooldown section title
            Label lblCooldownTitle = new Label();
            lblCooldownTitle.Text = "Button Cooldown Settings";
            lblCooldownTitle.Font = new Font("Segoe UI", 14, FontStyle.Bold);
            lblCooldownTitle.ForeColor = Color.DarkBlue;
            lblCooldownTitle.AutoSize = true;
            lblCooldownTitle.Location = new Point(20, yPos);
            panelMain.Controls.Add(lblCooldownTitle);

            yPos += 40;

            // Cooldown label
            lblCooldown = new Label();
            lblCooldown.Text = "Cooldown (seconds):";
            lblCooldown.Font = new Font("Segoe UI", 12, FontStyle.Regular);
            lblCooldown.AutoSize = true;
            lblCooldown.Location = new Point(40, yPos);
            panelMain.Controls.Add(lblCooldown);

            // Cooldown numeric up/down
            nudCooldown = new NumericUpDown();
            nudCooldown.Minimum = 1;
            nudCooldown.Maximum = 60;
            nudCooldown.Value = buttonCooldown;
            nudCooldown.Size = new Size(80, 30);
            nudCooldown.Location = new Point(200, yPos - 5);
            nudCooldown.Font = new Font("Segoe UI", 12, FontStyle.Regular);
            nudCooldown.BackColor = Color.White;
            nudCooldown.ForeColor = Color.Black;
            nudCooldown.TextAlign = HorizontalAlignment.Center;
            panelMain.Controls.Add(nudCooldown);

            // Clear cooldowns button
            btnClearCooldowns = new Button();
            btnClearCooldowns.Text = "Clear Active Cooldowns";
            btnClearCooldowns.Size = new Size(180, 30);
            btnClearCooldowns.Location = new Point(300, yPos - 5);
            btnClearCooldowns.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnClearCooldowns.BackColor = Color.DarkOrange;
            btnClearCooldowns.ForeColor = Color.White;
            btnClearCooldowns.FlatStyle = FlatStyle.Flat;
            btnClearCooldowns.Click += BtnClearCooldowns_Click;
            panelMain.Controls.Add(btnClearCooldowns);

            yPos += 40;

            // Cooldown description
            Label lblCooldownDesc = new Label();
            lblCooldownDesc.Text = "Prevents accidental double-clicks on chair buttons (1-60 seconds).";
            lblCooldownDesc.Font = new Font("Segoe UI", 10, FontStyle.Italic);
            lblCooldownDesc.AutoSize = false;
            lblCooldownDesc.Size = new Size(500, 40);
            lblCooldownDesc.Location = new Point(40, yPos);
            lblCooldownDesc.ForeColor = Color.Gray;
            panelMain.Controls.Add(lblCooldownDesc);

            yPos += 60;

            // Buttons panel
            Panel buttonPanel = new Panel();
            buttonPanel.Size = new Size(500, 50);
            buttonPanel.Location = new Point(20, yPos + 20);

            // Save button
            btnSave = new Button();
            btnSave.Text = "Save All Settings";
            btnSave.Size = new Size(150, 35);
            btnSave.Location = new Point(0, 0);
            btnSave.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnSave.BackColor = Color.Green;
            btnSave.ForeColor = Color.White;
            btnSave.FlatStyle = FlatStyle.Flat;
            btnSave.Click += BtnSave_Click;

            // Reset button
            btnReset = new Button();
            btnReset.Text = "Reset Bindings";
            btnReset.Size = new Size(150, 35);
            btnReset.Location = new Point(160, 0);
            btnReset.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnReset.BackColor = Color.Orange;
            btnReset.ForeColor = Color.White;
            btnReset.FlatStyle = FlatStyle.Flat;
            btnReset.Click += BtnReset_Click;

            // Default button
            btnDefault = new Button();
            btnDefault.Text = "Default Settings";
            btnDefault.Size = new Size(150, 35);
            btnDefault.Location = new Point(320, 0);
            btnDefault.Font = new Font("Segoe UI", 10, FontStyle.Regular);
            btnDefault.BackColor = Color.SteelBlue;
            btnDefault.ForeColor = Color.White;
            btnDefault.FlatStyle = FlatStyle.Flat;
            btnDefault.Click += BtnDefault_Click;

            buttonPanel.Controls.Add(btnSave);
            buttonPanel.Controls.Add(btnReset);
            buttonPanel.Controls.Add(btnDefault);

            // Add controls to main panel
            panelMain.Controls.Add(lblTitle);
            panelMain.Controls.Add(lblInstructions);

            for (int i = 0; i < 8; i++)
            {
                panelMain.Controls.Add(chairLabels[i]);
                panelMain.Controls.Add(keyLabels[i]);
                panelMain.Controls.Add(bindButtons[i]);
            }

            panelMain.Controls.Add(buttonPanel);

            // Add main panel to user control
            this.Controls.Add(panelMain);

            // Set up key handling properly for special keys
            this.PreviewKeyDown += UcSettings_PreviewKeyDown;
            this.KeyDown += UcSettings_KeyDown;
            this.KeyPress += UcSettings_KeyPress;

            // Handle focus for key capture
            foreach (var button in bindButtons)
            {
                button.GotFocus += (s, e) => { this.Focus(); };
            }
        }

        // Load cooldown setting from database
        private void LoadCooldownSetting()
        {
            try
            {
                buttonCooldown = Database.GetButtonCooldown();
                if (nudCooldown != null && !nudCooldown.IsDisposed)
                {
                    nudCooldown.Value = buttonCooldown;
                }
            }
            catch
            {
                buttonCooldown = 3; // Default
                if (nudCooldown != null && !nudCooldown.IsDisposed)
                {
                    nudCooldown.Value = buttonCooldown;
                }
            }
        }

        // Save cooldown setting to database
        private void SaveCooldownSetting()
        {
            try
            {
                int cooldown = (int)nudCooldown.Value;
                Database.SaveButtonCooldown(cooldown);
                buttonCooldown = cooldown;

                // Update GlobalKeyboardHook cooldown if it exists
                UpdateGlobalHookCooldown(cooldown);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving cooldown setting: {ex.Message}", "Save Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Update GlobalKeyboardHook cooldown
        private void UpdateGlobalHookCooldown(int cooldownSeconds)
        {
            try
            {
                // Update the settings hook
                if (settingsHook != null)
                {
                    settingsHook.UpdateCooldown(cooldownSeconds);
                }

                // Also update frmQueueDisplay's cooldown if it is open
                var queueDisplay = Application.OpenForms.OfType<frmQueueDisplay>().FirstOrDefault();
                if (queueDisplay != null && !queueDisplay.IsDisposed)
                {
                    queueDisplay.UpdateCooldownSeconds(cooldownSeconds);
                }
            }
            catch { }
        }

        // Clear all active cooldowns
        private void BtnClearCooldowns_Click(object sender, EventArgs e)
        {
            try
            {
                var result = MessageBox.Show("Clear all active button cooldowns?\n\n" +
                                           "This will immediately make all buttons pressable again.",
                                           "Clear Cooldowns",
                                           MessageBoxButtons.YesNo,
                                           MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    // Clear cooldowns in settings hook
                    if (settingsHook != null)
                    {
                        settingsHook.ClearAllCooldowns();
                    }

                    // Also clear frmQueueDisplay's chair cooldowns
                    var queueDisplay = Application.OpenForms.OfType<frmQueueDisplay>().FirstOrDefault();
                    if (queueDisplay != null && !queueDisplay.IsDisposed)
                    {
                        queueDisplay.ClearAllCooldowns();
                    }

                    MessageBox.Show("All active cooldowns have been cleared.", "Cooldowns Cleared",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error clearing cooldowns: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeSettingsHook()
        {
            try
            {
                settingsHook = new GlobalKeyboardHook();
                settingsHook.KeyPressed += SettingsHook_KeyPressed;
                settingsHook.Hook();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing keyboard hook: {ex.Message}");
            }
        }

        private void SettingsHook_KeyPressed(object sender, KeyPressedEventArgs e)
        {
            if (currentBindingChair > 0)
            {
                // Invoke on UI thread
                if (this.InvokeRequired)
                {
                    this.Invoke(new Action<Keys>(HandleKeyPress), e.KeyCode);
                }
                else
                {
                    HandleKeyPress(e.KeyCode);
                }
            }
        }

        private void UcSettings_PreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            // This allows special keys like Tab, Function keys to be processed
            e.IsInputKey = true;

            // IMPORTANT: Tell Windows that F13-F20 are input keys
            if (e.KeyCode >= Keys.F13 && e.KeyCode <= Keys.F20)
            {
                e.IsInputKey = true;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // This captures ALL keys, including F13-F20
            if (currentBindingChair > 0)
            {
                // Check if it's a valid key for binding
                if (IsValidBindingKey(keyData))
                {
                    // Process the key press
                    HandleKeyPress(keyData);
                    return true; // Key handled
                }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private bool IsValidBindingKey(Keys key)
        {
            // Don't allow modifier keys alone
            if (key == Keys.ShiftKey || key == Keys.ControlKey ||
                key == Keys.Menu || key == Keys.LWin || key == Keys.RWin ||
                key == Keys.Shift || key == Keys.Control || key == Keys.Alt)
            {
                return false;
            }

            // Allow F13-F20 (Pico buttons)
            if (key >= Keys.F13 && key <= Keys.F20)
            {
                return true;
            }

            // Allow other keys
            return true;
        }

        private void UcSettings_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Handle regular key presses (not needed for special keys)
        }

        private void UcSettings_KeyDown(object sender, KeyEventArgs e)
        {
            if (currentBindingChair > 0)
            {
                // Don't allow modifier keys alone
                if (e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.ControlKey ||
                    e.KeyCode == Keys.Menu || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin ||
                    e.KeyCode == Keys.Shift || e.KeyCode == Keys.Control || e.KeyCode == Keys.Alt)
                {
                    return;
                }

                // Escape cancels binding
                if (e.KeyCode == Keys.Escape)
                {
                    CancelBinding();
                    return;
                }

                // Process the key
                HandleKeyPress(e.KeyCode);
            }
        }

        private void HandleKeyPress(Keys keyCode)
        {
            if (currentBindingChair == 0) return;

            // Check if key is already bound
            bool keyAlreadyBound = false;
            int existingChair = 0;

            foreach (var binding in chairBindings)
            {
                if (binding.Value == keyCode && binding.Key != currentBindingChair)
                {
                    keyAlreadyBound = true;
                    existingChair = binding.Key;
                    break;
                }
            }

            if (keyAlreadyBound)
            {
                var result = MessageBox.Show(
                    $"Key '{keyCode}' is already bound to Chair {existingChair}.\n\n" +
                    "Do you want to reassign it to this chair?",
                    "Key Already Bound",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.No)
                {
                    return;
                }

                // Remove binding from existing chair
                chairBindings[existingChair] = Keys.None;
                keyLabels[existingChair - 1].Text = "None";
            }

            // Set the binding
            chairBindings[currentBindingChair] = keyCode;
            keyLabels[currentBindingChair - 1].Text = keyCode.ToString();

            // Update button text
            int buttonIndex = currentBindingChair - 1;
            bindButtons[buttonIndex].Text = "Bind";
            bindButtons[buttonIndex].BackColor = Color.SteelBlue;
            bindButtons[buttonIndex].ForeColor = Color.White;

            // Play success sound when binding is set
            System.Media.SystemSounds.Beep.Play();

            // Show confirmation
            MessageBox.Show($"Chair {currentBindingChair} bound to {keyCode}\n\n" +
                          $"Button cooldown: {buttonCooldown} seconds\n",
                          "Binding Set",
                          MessageBoxButtons.OK,
                          MessageBoxIcon.Information);

            // Reset title
            lblTitle.Text = "Chair Button Settings";

            // Reset binding state
            currentBindingChair = 0;
        }

        private void CancelBinding()
        {
            currentBindingChair = 0;
            ResetBindButtonText();
            lblTitle.Text = "Chair Button Settings";
            lblTitle.ForeColor = Color.DarkRed;
        }

        private void LoadBindings()
        {
            // Initialize dictionary
            chairBindings = new Dictionary<int, Keys>();

            // Try to load from settings
            for (int i = 1; i <= 8; i++)
            {
                // Create default settings if they don't exist
                if (Properties.Settings.Default[$"Chair{i}Binding"] == null)
                {
                    Properties.Settings.Default[$"Chair{i}Binding"] = "";
                }

                string keyName = Properties.Settings.Default[$"Chair{i}Binding"] as string;

                if (!string.IsNullOrEmpty(keyName) && Enum.TryParse(keyName, out Keys key))
                {
                    chairBindings[i] = key;
                    keyLabels[i - 1].Text = key.ToString();
                }
                else
                {
                    chairBindings[i] = Keys.None;
                    keyLabels[i - 1].Text = "None";
                }
            }
        }

        private void SaveBindings()
        {
            try
            {
                // Save to settings
                for (int i = 1; i <= 8; i++)
                {
                    if (chairBindings.ContainsKey(i))
                    {
                        Properties.Settings.Default[$"Chair{i}Binding"] = chairBindings[i].ToString();
                    }
                }

                Properties.Settings.Default.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving bindings: {ex.Message}", "Save Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Update BtnSave_Click to save cooldown too
        private void BtnSave_Click(object sender, EventArgs e)
        {
            SaveBindings();
            SaveCooldownSetting();

            // Play success sound when settings are saved
            System.Media.SystemSounds.Beep.Play();

            MessageBox.Show("All settings saved successfully!\n\n" +
                          $"• Chair bindings saved\n" +
                          $"• Button cooldown: {(int)nudCooldown.Value} seconds\n" +
                          "Please restart the application to apply the new settings.",
                          "Settings Saved",
                          MessageBoxButtons.OK,
                          MessageBoxIcon.Information);
        }

        private void BindButton_Click(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            if (btn != null && btn.Tag != null)
            {
                int chairNumber = (int)btn.Tag;
                currentBindingChair = chairNumber;

                // Request focus to capture keys
                this.Focus();

                // Highlight the button being bound
                btn.Text = "Press Key...";
                btn.BackColor = Color.Gold;
                btn.ForeColor = Color.Black;

                // Reset other buttons
                for (int i = 0; i < 8; i++)
                {
                    if ((int)bindButtons[i].Tag != chairNumber)
                    {
                        bindButtons[i].Text = "Bind";
                        bindButtons[i].BackColor = Color.SteelBlue;
                        bindButtons[i].ForeColor = Color.White;
                    }
                }

                // Show instructions
                lblTitle.Text = $"Press any key or Pico button for Chair {chairNumber} (Esc to cancel)...";
                lblTitle.ForeColor = Color.DarkBlue;
            }
        }

        private void ResetBindButtonText()
        {
            for (int i = 0; i < 8; i++)
            {
                bindButtons[i].Text = "Bind";
                bindButtons[i].BackColor = Color.SteelBlue;
                bindButtons[i].ForeColor = Color.White;
            }
            currentBindingChair = 0;
            lblTitle.Text = "Chair Button Settings";
            lblTitle.ForeColor = Color.DarkRed;
        }

        private void BtnReset_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show("Reset all bindings to None?\n\n" +
                                       "This will clear all chair key bindings.",
                                       "Reset Bindings",
                                       MessageBoxButtons.YesNo,
                                       MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                for (int i = 1; i <= 8; i++)
                {
                    chairBindings[i] = Keys.None;
                    keyLabels[i - 1].Text = "None";
                }

                MessageBox.Show("All bindings reset to None.", "Bindings Reset",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnDefault_Click(object sender, EventArgs e)
        {
            var result = MessageBox.Show("Set all settings to defaults?\n\n" +
                                       "Chair Bindings:\n" +
                                       "• Chair 1: D1\n• Chair 2: D2\n• Chair 3: D3\n• Chair 4: D4\n" +
                                       "• Chair 5: D5\n• Chair 6: D6\n• Chair 7: D7\n• Chair 8: D8\n\n" +
                                       "Button Cooldown:\n" +
                                       "• 3 seconds\n\n" +
                                       "This will reset all current bindings and cooldown.",
                                       "Default Settings",
                                       MessageBoxButtons.YesNo,
                                       MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                // Set default number keys
                chairBindings[1] = Keys.D1;
                chairBindings[2] = Keys.D2;
                chairBindings[3] = Keys.D3;
                chairBindings[4] = Keys.D4;
                chairBindings[5] = Keys.D5;
                chairBindings[6] = Keys.D6;
                chairBindings[7] = Keys.D7;
                chairBindings[8] = Keys.D8;

                // Update labels
                for (int i = 0; i < 8; i++)
                {
                    keyLabels[i].Text = chairBindings[i + 1].ToString();
                }

                // Set default cooldown
                nudCooldown.Value = 3;

                MessageBox.Show("Default settings applied.\n\n" +
                              "• Chair bindings: D1-D8 keys\n" +
                              "• Button cooldown: 3 seconds\n\n" +
                              "Click 'Save All Settings' to save.",
                              "Defaults Applied",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Information);
            }
        }

        // Public method to get a chair's binding
        public Keys GetChairBinding(int chairNumber)
        {
            if (chairBindings != null && chairBindings.ContainsKey(chairNumber))
            {
                return chairBindings[chairNumber];
            }
            return Keys.None;
        }

        // Public method to get all bindings
        public Dictionary<int, Keys> GetAllBindings()
        {
            if (chairBindings == null)
            {
                LoadBindings();
            }
            return new Dictionary<int, Keys>(chairBindings);
        }

        // Method to check if a key is bound to any chair
        public int GetChairFromKey(Keys key)
        {
            if (chairBindings == null)
            {
                LoadBindings();
            }

            foreach (var binding in chairBindings)
            {
                if (binding.Value == key)
                {
                    return binding.Key;
                }
            }
            return 0; // 0 means not bound
        }

        // Get current cooldown setting
        public int GetCooldownSetting()
        {
            return buttonCooldown;
        }

        // Public method to refresh bindings display
        public void RefreshBindingsDisplay()
        {
            LoadBindings();
            LoadCooldownSetting();
        }

        // REMOVE this Dispose method since it's already in the designer file!
        // protected override void Dispose(bool disposing) { ... }

        // Handle the designer's Load event requirement
        private void ucSettings_Load(object sender, EventArgs e)
        {
            // This method is needed for the designer
            // Actual initialization happens in constructor
        }
    }
}