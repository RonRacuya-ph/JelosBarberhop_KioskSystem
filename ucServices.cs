using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucServices : UserControl
    {
        public ucServices()
        {
            InitializeComponent();
        }

        private void ucServices_Load(object sender, EventArgs e)
        {
            LoadServices();
        }

        public void LoadServices()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var da = new SQLiteDataAdapter("SELECT ServiceID, ServiceName, Price FROM Services ORDER BY ServiceName", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgvServices.DataSource = dt;
                    }
                }

                ConfigureDataGridView();
                dgvServices.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading services: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridView()
        {
            // Hide ServiceID column
            if (dgvServices.Columns.Contains("ServiceID"))
            {
                dgvServices.Columns["ServiceID"].Visible = false;
            }

            // Configure ServiceName column
            if (dgvServices.Columns.Contains("ServiceName"))
            {
                dgvServices.Columns["ServiceName"].HeaderText = "Service Name";
                dgvServices.Columns["ServiceName"].Width = 250;
                dgvServices.Columns["ServiceName"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }

            // Configure Price column
            if (dgvServices.Columns.Contains("Price"))
            {
                dgvServices.Columns["Price"].HeaderText = "Price (₱)";
                dgvServices.Columns["Price"].Width = 150;
                dgvServices.Columns["Price"].DefaultCellStyle.Format = "₱#,##0.00";
                dgvServices.Columns["Price"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvServices.Columns["Price"].DefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            }

            // Styling
            dgvServices.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dgvServices.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 255);
            dgvServices.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvServices.EnableHeadersVisualStyles = false;
            dgvServices.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(70, 130, 180);
            dgvServices.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvServices.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            dgvServices.ColumnHeadersHeight = 40;

            dgvServices.RowTemplate.Height = 35;
            dgvServices.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            dgvServices.ReadOnly = true;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            string name = Prompt.ShowDialog("Enter service name:", "Add Service");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Service name cannot be empty.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string priceStr = Prompt.ShowDialog("Enter service price:", "Add Service");
            if (!decimal.TryParse(priceStr, out decimal price) || price < 0)
            {
                MessageBox.Show("Please enter a valid positive price.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if service already exists
            if (ServiceExists(name.Trim()))
            {
                MessageBox.Show($"A service named '{name.Trim()}' already exists.", "Duplicate Service",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("INSERT INTO Services (ServiceName, Price) VALUES (@name, @price)", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name.Trim());
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadServices();
                DataUpdateNotifier.NotifyServicesUpdated(); // NEW: Notify other forms
                MessageBox.Show("Service added successfully!", "Success",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding service: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvServices.CurrentRow == null || !dgvServices.Columns.Contains("ServiceID"))
            {
                MessageBox.Show("Please select a service to edit.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int serviceId = Convert.ToInt32(dgvServices.CurrentRow.Cells["ServiceID"].Value);
            string oldName = dgvServices.CurrentRow.Cells["ServiceName"].Value?.ToString() ?? "";
            string oldPrice = dgvServices.CurrentRow.Cells["Price"].Value?.ToString() ?? "";

            string name = Prompt.ShowDialog("Edit service name:", "Edit Service", oldName);
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Service name cannot be empty.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string priceStr = Prompt.ShowDialog("Edit service price:", "Edit Service", oldPrice);
            if (!decimal.TryParse(priceStr, out decimal price) || price < 0)
            {
                MessageBox.Show("Please enter a valid positive price.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if new name conflicts with another service (excluding current)
            if (name.Trim() != oldName && ServiceExists(name.Trim()))
            {
                MessageBox.Show($"A service named '{name.Trim()}' already exists.", "Duplicate Service",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("UPDATE Services SET ServiceName = @name, Price = @price WHERE ServiceID = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name.Trim());
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@id", serviceId);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadServices();
                DataUpdateNotifier.NotifyServicesUpdated(); // NEW: Notify other forms
                MessageBox.Show("Service updated successfully!", "Success",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating service: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            LoadServices();
            DataUpdateNotifier.NotifyServicesUpdated();
            MessageBox.Show("Services list refreshed and all forms updated.", "Update Complete",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvServices.CurrentRow == null || !dgvServices.Columns.Contains("ServiceID"))
            {
                MessageBox.Show("Please select a service to delete.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int serviceId = Convert.ToInt32(dgvServices.CurrentRow.Cells["ServiceID"].Value);
            string serviceName = dgvServices.CurrentRow.Cells["ServiceName"].Value?.ToString() ?? "this service";

            // Check if service is being used in any reservations
            if (IsServiceInUse(serviceId))
            {
                MessageBox.Show($"Cannot delete '{serviceName}' because it is currently assigned to one or more reservations.\n\nPlease update those reservations first.",
                              "Service In Use", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to delete '{serviceName}'?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    {
                        using (var cmd = new SQLiteCommand("DELETE FROM Services WHERE ServiceID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", serviceId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadServices();
                    DataUpdateNotifier.NotifyServicesUpdated(); // NEW: Notify other forms
                    MessageBox.Show("Service deleted successfully!", "Success",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error deleting service: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool ServiceExists(string serviceName)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Services WHERE ServiceName = @name", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", serviceName);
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

        private bool IsServiceInUse(int serviceId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Reservations WHERE ServiceID = @serviceId", conn))
                    {
                        cmd.Parameters.AddWithValue("@serviceId", serviceId);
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
            dgvServices.ClearSelection();
            if (dgvServices.Rows.Count > 0)
                dgvServices.FirstDisplayedScrollingRowIndex = 0;
        }

        private void dgvServices_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            if (dgvServices.Columns[e.ColumnIndex].Name == "Price" && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal price))
                {
                    e.Value = price.ToString("₱#,##0.00");
                    e.FormattingApplied = true;
                }
            }
        }

        private void dgvServices_SelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection = dgvServices.CurrentRow != null;
            btnEdit.Enabled = hasSelection;
            btnDelete.Enabled = hasSelection;
        }

        private void dgvServices_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvServices.Rows.Count) return;

            var row = dgvServices.Rows[e.RowIndex];
            if (row.Cells["Price"].Value != null)
            {
                if (decimal.TryParse(row.Cells["Price"].Value.ToString(), out decimal price))
                {
                    if (price >= 200)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 255, 200);
                        row.DefaultCellStyle.Font = new Font(dgvServices.Font, FontStyle.Bold);
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 220, 180);
                    }
                }
            }
        }

        private void dgvServices_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                btnEdit.PerformClick();
            }
        }
    }
}