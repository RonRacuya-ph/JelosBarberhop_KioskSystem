using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucChairs : UserControl
    {
        private const int TOTAL_CHAIRS = 8; // Only 8 chairs now

        public ucChairs()
        {
            InitializeComponent();
            dgvChairs.DataError += dgvChairs_DataError;
        }

        private void dgvChairs_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            if (e.ColumnIndex >= 0 && dgvChairs.Columns[e.ColumnIndex].Name == "IsAvailable")
            {
                e.ThrowException = false;
                e.Cancel = true;
            }
        }

        private void ucChairs_Load(object sender, EventArgs e)
        {
            LoadChairs();
        }

        public void LoadChairs()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // Ensure exactly 8 chairs exist
                    EnsureChairPositions();

                    // Query all chairs (should be exactly 8)
                    string query = "SELECT ChairID, ChairName, BarberName, IsAvailable FROM Chairs ORDER BY ChairID";

                    using (var da = new SQLiteDataAdapter(query, conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);

                        // Verify we have exactly 8 chairs
                        if (dt.Rows.Count != TOTAL_CHAIRS)
                        {
                            // Recreate chairs if count doesn't match
                            RecreateAllChairs();
                            da.Fill(dt); // Refill after recreation
                        }

                        // Add display columns
                        dt.Columns.Add("Number", typeof(int));
                        dt.Columns.Add("AvailableDisplay", typeof(string));

                        for (int i = 0; i < dt.Rows.Count; i++)
                        {
                            dt.Rows[i]["Number"] = i + 1;

                            // Set availability display
                            if (dt.Rows[i]["IsAvailable"] != DBNull.Value)
                            {
                                int isAvailableInt = Convert.ToInt32(dt.Rows[i]["IsAvailable"]);
                                dt.Rows[i]["AvailableDisplay"] = isAvailableInt == 1 ? "Yes" : "No";
                            }
                            else
                            {
                                dt.Rows[i]["AvailableDisplay"] = "No";
                                dt.Rows[i]["IsAvailable"] = 0; // Default to unavailable
                            }

                            // Ensure BarberName is not null for display
                            if (dt.Rows[i]["BarberName"] == DBNull.Value)
                            {
                                dt.Rows[i]["BarberName"] = "";
                            }

                            // Ensure ChairName has a default value
                            if (dt.Rows[i]["ChairName"] == DBNull.Value || string.IsNullOrEmpty(dt.Rows[i]["ChairName"].ToString()))
                            {
                                dt.Rows[i]["ChairName"] = $"Chair {dt.Rows[i]["ChairID"]}";
                            }
                        }

                        // Set column order
                        dt.Columns["Number"].SetOrdinal(0);

                        dgvChairs.DataSource = dt;
                        ConfigureDataGridView();
                    }
                }

                dgvChairs.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading chairs: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridView()
        {
            // Hide internal columns
            if (dgvChairs.Columns.Contains("ChairID"))
                dgvChairs.Columns["ChairID"].Visible = false;

            if (dgvChairs.Columns.Contains("IsAvailable"))
                dgvChairs.Columns["IsAvailable"].Visible = false;

            // Configure Number column
            if (dgvChairs.Columns.Contains("Number"))
            {
                dgvChairs.Columns["Number"].HeaderText = "#";
                dgvChairs.Columns["Number"].Width = 40;
                dgvChairs.Columns["Number"].ReadOnly = true;
                dgvChairs.Columns["Number"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            }

            // Configure ChairName column
            if (dgvChairs.Columns.Contains("ChairName"))
            {
                dgvChairs.Columns["ChairName"].HeaderText = "Chair Name";
                dgvChairs.Columns["ChairName"].Width = 150;
            }

            // Configure BarberName column
            if (dgvChairs.Columns.Contains("BarberName"))
            {
                dgvChairs.Columns["BarberName"].HeaderText = "Assigned Barber";
                dgvChairs.Columns["BarberName"].Width = 150;
            }

            // Configure AvailableDisplay column
            if (dgvChairs.Columns.Contains("AvailableDisplay"))
            {
                dgvChairs.Columns["AvailableDisplay"].HeaderText = "Available";
                dgvChairs.Columns["AvailableDisplay"].Width = 80;
                dgvChairs.Columns["AvailableDisplay"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                dgvChairs.Columns["AvailableDisplay"].ReadOnly = true;
            }

            // Styling
            dgvChairs.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dgvChairs.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 255);
            dgvChairs.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvChairs.EnableHeadersVisualStyles = false;
            dgvChairs.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(70, 130, 180);
            dgvChairs.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvChairs.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            dgvChairs.ColumnHeadersHeight = 40;
            dgvChairs.RowTemplate.Height = 35;
            dgvChairs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Apply row coloring based on availability
            foreach (DataGridViewRow row in dgvChairs.Rows)
            {
                if (row.Cells["AvailableDisplay"].Value != null)
                {
                    string displayValue = row.Cells["AvailableDisplay"].Value.ToString();
                    bool isAvailable = displayValue == "Yes";

                    if (!isAvailable)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 240, 240); // Light red for unavailable
                        row.DefaultCellStyle.ForeColor = Color.Gray;
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(255, 220, 220);
                        row.DefaultCellStyle.SelectionForeColor = Color.Gray;
                    }
                    else
                    {
                        row.DefaultCellStyle.BackColor = Color.White;
                        row.DefaultCellStyle.ForeColor = Color.Black;
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 255);
                        row.DefaultCellStyle.SelectionForeColor = Color.Black;
                    }
                }
            }
        }

        private void EnsureChairPositions()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // First, check if we have exactly 8 chairs
                    using (var countCmd = new SQLiteCommand("SELECT COUNT(*) FROM Chairs", conn))
                    {
                        int chairCount = Convert.ToInt32(countCmd.ExecuteScalar());

                        if (chairCount != TOTAL_CHAIRS)
                        {
                            // Delete all chairs and recreate exactly 8
                            RecreateAllChairs();
                            return;
                        }
                    }

                    // Ensure each chair position exists
                    for (int i = 1; i <= TOTAL_CHAIRS; i++)
                    {
                        using (var checkCmd = new SQLiteCommand("SELECT COUNT(*) FROM Chairs WHERE ChairID = @id", conn))
                        {
                            checkCmd.Parameters.AddWithValue("@id", i);
                            int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                            if (count == 0)
                            {
                                // Insert missing chair
                                using (var insertCmd = new SQLiteCommand(
                                    "INSERT INTO Chairs (ChairID, ChairName, BarberName, IsAvailable) VALUES (@id, @name, @barber, @available)", conn))
                                {
                                    insertCmd.Parameters.AddWithValue("@id", i);
                                    insertCmd.Parameters.AddWithValue("@name", $"Chair {i}");
                                    insertCmd.Parameters.AddWithValue("@barber", DBNull.Value);
                                    insertCmd.Parameters.AddWithValue("@available", 1);
                                    insertCmd.ExecuteNonQuery();
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error ensuring chair positions: {ex.Message}");
            }
        }

        private void RecreateAllChairs()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // Delete all chairs
                    using (var deleteCmd = new SQLiteCommand("DELETE FROM Chairs", conn))
                    {
                        deleteCmd.ExecuteNonQuery();
                    }

                    // Create exactly 8 chairs
                    for (int i = 1; i <= TOTAL_CHAIRS; i++)
                    {
                        using (var insertCmd = new SQLiteCommand(
                            "INSERT INTO Chairs (ChairID, ChairName, BarberName, IsAvailable) VALUES (@id, @name, @barber, @available)", conn))
                        {
                            insertCmd.Parameters.AddWithValue("@id", i);
                            insertCmd.Parameters.AddWithValue("@name", $"Chair {i}");
                            insertCmd.Parameters.AddWithValue("@barber", DBNull.Value);
                            insertCmd.Parameters.AddWithValue("@available", 1);
                            insertCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error recreating chairs: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvChairs.CurrentRow == null || !dgvChairs.Columns.Contains("ChairID"))
            {
                MessageBox.Show("Please select a chair to edit.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int chairId = Convert.ToInt32(dgvChairs.CurrentRow.Cells["ChairID"].Value);

            // Validate chair ID is within 1-8
            if (chairId < 1 || chairId > TOTAL_CHAIRS)
            {
                MessageBox.Show($"Invalid chair ID. Chairs must be between 1 and {TOTAL_CHAIRS}.", "Invalid Chair",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string oldName = dgvChairs.CurrentRow.Cells["ChairName"].Value?.ToString() ?? "";
            string oldBarber = dgvChairs.CurrentRow.Cells["BarberName"].Value?.ToString() ?? "";

            List<string> barberList = GetBarberList();

            using (var editForm = new Form()
            {
                Text = $"Edit Chair {chairId}",
                Size = new Size(400, 220),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblName = new Label() { Text = "Chair Name:", Location = new Point(20, 20), AutoSize = true };
                var txtName = new TextBox() { Location = new Point(150, 20), Width = 200, Text = oldName };

                var lblBarber = new Label() { Text = "Assigned Barber:", Location = new Point(20, 60), AutoSize = true };
                var cmbBarber = new ComboBox() { Location = new Point(150, 60), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };

                // Add empty option and all barbers
                cmbBarber.Items.Add(""); // Empty selection
                foreach (string barber in barberList)
                {
                    cmbBarber.Items.Add(barber);
                }

                // Set current selection
                if (!string.IsNullOrEmpty(oldBarber))
                {
                    if (barberList.Contains(oldBarber))
                        cmbBarber.SelectedItem = oldBarber;
                    else
                        cmbBarber.SelectedIndex = 0;
                }
                else
                {
                    cmbBarber.SelectedIndex = 0;
                }

                var btnOK = new Button() { Text = "Save", Location = new Point(150, 120), Width = 100 };
                var btnCancel = new Button() { Text = "Cancel", Location = new Point(260, 120), Width = 100 };

                btnOK.Click += (s, ev) =>
                {
                    string name = txtName.Text.Trim();
                    string barber = cmbBarber.SelectedItem?.ToString()?.Trim() ?? "";

                    // Use default name if empty
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        name = $"Chair {chairId}";
                    }

                    try
                    {
                        using (var conn = Database.GetConnection())
                        {
                            using (var cmd = new SQLiteCommand(
                                "UPDATE Chairs SET ChairName = @name, BarberName = @barber WHERE ChairID = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@name", name);
                                cmd.Parameters.AddWithValue("@barber", string.IsNullOrWhiteSpace(barber) ? DBNull.Value : (object)barber);
                                cmd.Parameters.AddWithValue("@id", chairId);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        LoadChairs();
                        DataUpdateNotifier.NotifyChairsUpdated();
                        MessageBox.Show("Chair updated successfully.", "Success",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        editForm.DialogResult = DialogResult.OK;
                        editForm.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error updating chair: {ex.Message}", "Error",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                btnCancel.Click += (s, ev) =>
                {
                    editForm.DialogResult = DialogResult.Cancel;
                    editForm.Close();
                };

                editForm.Controls.AddRange(new Control[] { lblName, txtName, lblBarber, cmbBarber, btnOK, btnCancel });
                editForm.AcceptButton = btnOK;
                editForm.CancelButton = btnCancel;
                editForm.ShowDialog();
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            LoadChairs();
            DataUpdateNotifier.NotifyChairsUpdated();
            MessageBox.Show($"Chairs refreshed (1-{TOTAL_CHAIRS}) and all forms updated.", "Update Complete",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvChairs.CurrentRow == null || !dgvChairs.Columns.Contains("ChairID"))
            {
                MessageBox.Show("Please select a chair to clear.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int chairId = Convert.ToInt32(dgvChairs.CurrentRow.Cells["ChairID"].Value);
            string chairName = dgvChairs.CurrentRow.Cells["ChairName"].Value?.ToString() ?? $"Chair {chairId}";

            if (MessageBox.Show($"Remove barber assignment from '{chairName}'?\n\n" +
                               "Note: The chair will remain in the system but will have no assigned barber.",
                               "Confirm Clear", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                               MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    {
                        using (var cmd = new SQLiteCommand(
                            "UPDATE Chairs SET BarberName = NULL WHERE ChairID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", chairId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadChairs();
                    DataUpdateNotifier.NotifyChairsUpdated();
                    MessageBox.Show("Barber assignment cleared from chair.", "Success",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error clearing chair: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvChairs.ClearSelection();
            if (dgvChairs.Rows.Count > 0)
                dgvChairs.FirstDisplayedScrollingRowIndex = 0;
        }

        private void btnToggleAvailability_Click(object sender, EventArgs e)
        {
            if (dgvChairs.CurrentRow == null || !dgvChairs.Columns.Contains("ChairID"))
            {
                MessageBox.Show("Please select a chair to toggle availability.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int chairId = Convert.ToInt32(dgvChairs.CurrentRow.Cells["ChairID"].Value);

            // Validate chair ID is within 1-8
            if (chairId < 1 || chairId > TOTAL_CHAIRS)
            {
                MessageBox.Show($"Invalid chair ID. Chairs must be between 1 and {TOTAL_CHAIRS}.", "Invalid Chair",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string chairName = dgvChairs.CurrentRow.Cells["ChairName"].Value?.ToString() ?? $"Chair {chairId}";
            string currentDisplayValue = dgvChairs.CurrentRow.Cells["AvailableDisplay"].Value?.ToString() ?? "No";
            bool isAvailable = currentDisplayValue == "Yes";
            int newAvailability = isAvailable ? 0 : 1;

            string currentStatus = isAvailable ? "Available (can be selected)" : "Unavailable (cannot be selected)";
            string newStatus = isAvailable ? "Unavailable" : "Available";

            string message = $"Chair: {chairName}\n" +
                           $"Current Status: {currentStatus}\n\n" +
                           $"Do you want to make this chair {newStatus.ToLower()}?\n\n" +
                           $"Note: If set to unavailable, this chair will not be selectable in the kiosk.";

            DialogResult result = MessageBox.Show(message, "Toggle Availability",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button1);

            if (result == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    {
                        using (var cmd = new SQLiteCommand(
                            "UPDATE Chairs SET IsAvailable = @available WHERE ChairID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@available", newAvailability);
                            cmd.Parameters.AddWithValue("@id", chairId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadChairs();
                    DataUpdateNotifier.NotifyChairsUpdated();

                    string statusMessage = newAvailability == 1
                        ? $"Chair '{chairName}' is now available and can be selected."
                        : $"Chair '{chairName}' is now unavailable and cannot be selected.";

                    MessageBox.Show(statusMessage, "Availability Updated",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error updating availability: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private List<string> GetBarberList()
        {
            List<string> barbers = new List<string>();

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT BarberName FROM Barbers WHERE BarberName IS NOT NULL AND BarberName != '' ORDER BY BarberName", conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string barberName = reader["BarberName"].ToString();
                            if (!string.IsNullOrWhiteSpace(barberName))
                            {
                                barbers.Add(barberName.Trim());
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting barber list: {ex.Message}");
            }

            return barbers;
        }

        private void dgvChairs_SelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection = dgvChairs.CurrentRow != null;
            btnEdit.Enabled = hasSelection;
            btnDelete.Enabled = hasSelection;
            btnToggleAvailability.Enabled = hasSelection;
        }

        private void dgvChairs_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                btnEdit.PerformClick();
            }
        }

        // NEW: Reset All Chairs button (optional - you can add this button to your form)
        private void btnResetAll_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show($"This will reset ALL {TOTAL_CHAIRS} chairs to their default state.\n\n" +
                               "All chair names will revert to 'Chair X' and all barber assignments will be cleared.\n\n" +
                               "Continue?", "Reset All Chairs", MessageBoxButtons.YesNo,
                               MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                try
                {
                    RecreateAllChairs();
                    LoadChairs();
                    DataUpdateNotifier.NotifyChairsUpdated();
                    MessageBox.Show($"All {TOTAL_CHAIRS} chairs have been reset to default.", "Reset Complete",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error resetting chairs: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }
}