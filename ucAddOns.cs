using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucAddOns : UserControl
    {
        public ucAddOns()
        {
            InitializeComponent();
        }

        private void ucAddOns_Load(object sender, EventArgs e)
        {
            LoadAddOns();
        }

        public void LoadAddOns()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var da = new SQLiteDataAdapter("SELECT AddOnID, AddOnName, Price FROM AddOns ORDER BY AddOnName", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgvAddOns.DataSource = dt;
                    }
                }

                ConfigureDataGridView();
                dgvAddOns.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading add-ons: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridView()
        {
            // Hide AddOnID column
            if (dgvAddOns.Columns.Contains("AddOnID"))
            {
                dgvAddOns.Columns["AddOnID"].Visible = false;
            }

            // Configure AddOnName column
            if (dgvAddOns.Columns.Contains("AddOnName"))
            {
                dgvAddOns.Columns["AddOnName"].HeaderText = "Add-On Name";
                dgvAddOns.Columns["AddOnName"].Width = 250;
                dgvAddOns.Columns["AddOnName"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }

            // Configure Price column
            if (dgvAddOns.Columns.Contains("Price"))
            {
                dgvAddOns.Columns["Price"].HeaderText = "Price (₱)";
                dgvAddOns.Columns["Price"].Width = 150;
                dgvAddOns.Columns["Price"].DefaultCellStyle.Format = "₱#,##0.00";
                dgvAddOns.Columns["Price"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvAddOns.Columns["Price"].DefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            }

            // Styling
            dgvAddOns.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dgvAddOns.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 255);
            dgvAddOns.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvAddOns.EnableHeadersVisualStyles = false;
            dgvAddOns.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(70, 130, 180);
            dgvAddOns.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvAddOns.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            dgvAddOns.ColumnHeadersHeight = 40;

            dgvAddOns.RowTemplate.Height = 35;
            dgvAddOns.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            dgvAddOns.ReadOnly = true;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            string name = Prompt.ShowDialog("Enter add-on name:", "Add Add-On");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Add-on name cannot be empty.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string priceStr = Prompt.ShowDialog("Enter price:", "Add Add-On");
            if (!decimal.TryParse(priceStr, out decimal price) || price < 0)
            {
                MessageBox.Show("Please enter a valid positive price.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if add-on already exists
            if (AddOnExists(name.Trim()))
            {
                MessageBox.Show($"An add-on named '{name.Trim()}' already exists.", "Duplicate Add-On",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("INSERT INTO AddOns (AddOnName, Price) VALUES (@name, @price)", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name.Trim());
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadAddOns();
                DataUpdateNotifier.NotifyAddOnsUpdated(); // NEW: Notify other forms
                MessageBox.Show("Add-on added successfully!", "Success",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding add-on: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvAddOns.CurrentRow == null || !dgvAddOns.Columns.Contains("AddOnID"))
            {
                MessageBox.Show("Please select an add-on to edit.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int addOnId = Convert.ToInt32(dgvAddOns.CurrentRow.Cells["AddOnID"].Value);
            string oldName = dgvAddOns.CurrentRow.Cells["AddOnName"].Value?.ToString() ?? "";
            string oldPrice = dgvAddOns.CurrentRow.Cells["Price"].Value?.ToString() ?? "";

            string name = Prompt.ShowDialog("Edit add-on name:", "Edit Add-On", oldName);
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Add-on name cannot be empty.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string priceStr = Prompt.ShowDialog("Edit price:", "Edit Add-On", oldPrice);
            if (!decimal.TryParse(priceStr, out decimal price) || price < 0)
            {
                MessageBox.Show("Please enter a valid positive price.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if new name conflicts with another add-on (excluding current)
            if (name.Trim() != oldName && AddOnExists(name.Trim()))
            {
                MessageBox.Show($"An add-on named '{name.Trim()}' already exists.", "Duplicate Add-On",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("UPDATE AddOns SET AddOnName = @name, Price = @price WHERE AddOnID = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name.Trim());
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@id", addOnId);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadAddOns();
                DataUpdateNotifier.NotifyAddOnsUpdated(); // NEW: Notify other forms
                MessageBox.Show("Add-on updated successfully!", "Success",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating add-on: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            LoadAddOns();
            DataUpdateNotifier.NotifyAddOnsUpdated();
            MessageBox.Show("Add-ons list refreshed and all forms updated.", "Update Complete",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvAddOns.CurrentRow == null || !dgvAddOns.Columns.Contains("AddOnID"))
            {
                MessageBox.Show("Please select an add-on to delete.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int addOnId = Convert.ToInt32(dgvAddOns.CurrentRow.Cells["AddOnID"].Value);
            string addOnName = dgvAddOns.CurrentRow.Cells["AddOnName"].Value?.ToString() ?? "this add-on";

            // Check if add-on is being used in any reservations
            if (IsAddOnInUse(addOnId))
            {
                MessageBox.Show($"Cannot delete '{addOnName}' because it is currently assigned to one or more reservations.\n\nPlease update those reservations first.",
                              "Add-On In Use", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to delete '{addOnName}'?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    {
                        using (var cmd = new SQLiteCommand("DELETE FROM AddOns WHERE AddOnID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", addOnId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadAddOns();
                    DataUpdateNotifier.NotifyAddOnsUpdated(); // NEW: Notify other forms
                    MessageBox.Show("Add-on deleted successfully!", "Success",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error deleting add-on: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool AddOnExists(string addOnName)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM AddOns WHERE AddOnName = @name", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", addOnName);
                        var result = cmd.ExecuteScalar();
                        return Convert.ToInt32(result) > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private bool IsAddOnInUse(int addOnId)
        {
            try
            {
                // Check if this add-on ID appears in any reservation's AddOnIDs comma-separated list
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand(
                        "SELECT COUNT(*) FROM Reservations WHERE AddOnIDs LIKE @pattern", conn))
                    {
                        // Search for addOnId in the comma-separated list
                        cmd.Parameters.AddWithValue("@pattern", $"%{addOnId}%");
                        var result = cmd.ExecuteScalar();
                        return Convert.ToInt32(result) > 0;
                    }
                }
            }
            catch
            {
                return false;
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvAddOns.ClearSelection();
            if (dgvAddOns.Rows.Count > 0)
                dgvAddOns.FirstDisplayedScrollingRowIndex = 0;
        }

        private void dgvAddOns_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            if (dgvAddOns.Columns[e.ColumnIndex].Name == "Price" && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal price))
                {
                    e.Value = price.ToString("₱#,##0.00");
                    e.FormattingApplied = true;
                }
            }
        }

        private void dgvAddOns_SelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection = dgvAddOns.CurrentRow != null;
            btnEdit.Enabled = hasSelection;
            btnDelete.Enabled = hasSelection;
        }

        private void dgvAddOns_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvAddOns.Rows.Count) return;

            var row = dgvAddOns.Rows[e.RowIndex];
            if (row.Cells["Price"].Value != null)
            {
                if (decimal.TryParse(row.Cells["Price"].Value.ToString(), out decimal price))
                {
                    if (price >= 100)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 255, 200);
                        row.DefaultCellStyle.Font = new Font(dgvAddOns.Font, FontStyle.Bold);
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 220, 180);
                    }
                }
            }
        }

        private void dgvAddOns_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                btnEdit.PerformClick();
            }
        }
    }
}