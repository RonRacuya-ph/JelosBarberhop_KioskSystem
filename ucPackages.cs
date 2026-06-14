using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucPackages : UserControl
    {
        public ucPackages()
        {
            InitializeComponent();
        }

        private void ucPackages_Load(object sender, EventArgs e)
        {
            LoadPackages();
        }

        public void LoadPackages()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var da = new SQLiteDataAdapter("SELECT PackageID, PackageName, Price FROM Packages ORDER BY PackageName", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgvPackages.DataSource = dt;
                    }
                }

                ConfigureDataGridView();
                dgvPackages.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading packages: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridView()
        {
            // Hide PackageID column
            if (dgvPackages.Columns.Contains("PackageID"))
            {
                dgvPackages.Columns["PackageID"].Visible = false;
            }

            // Configure PackageName column
            if (dgvPackages.Columns.Contains("PackageName"))
            {
                dgvPackages.Columns["PackageName"].HeaderText = "Package Name";
                dgvPackages.Columns["PackageName"].Width = 300;
                dgvPackages.Columns["PackageName"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            }

            // Configure Price column
            if (dgvPackages.Columns.Contains("Price"))
            {
                dgvPackages.Columns["Price"].HeaderText = "Price (₱)";
                dgvPackages.Columns["Price"].Width = 150;
                dgvPackages.Columns["Price"].DefaultCellStyle.Format = "₱#,##0.00";
                dgvPackages.Columns["Price"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                dgvPackages.Columns["Price"].DefaultCellStyle.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            }

            // Styling
            dgvPackages.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dgvPackages.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 255);
            dgvPackages.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvPackages.EnableHeadersVisualStyles = false;
            dgvPackages.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(70, 130, 180);
            dgvPackages.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvPackages.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            dgvPackages.ColumnHeadersHeight = 40;

            dgvPackages.RowTemplate.Height = 35;
            dgvPackages.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;
            dgvPackages.ReadOnly = true;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            string name = Prompt.ShowDialog("Enter package name:", "Add Package");
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Package name cannot be empty.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string priceStr = Prompt.ShowDialog("Enter package price:", "Add Package");
            if (!decimal.TryParse(priceStr, out decimal price) || price < 0)
            {
                MessageBox.Show("Please enter a valid positive price.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("INSERT INTO Packages (PackageName, Price) VALUES (@name, @price)", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name.Trim());
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadPackages();
                DataUpdateNotifier.NotifyPackagesUpdated(); // NEW: Notify other forms
                MessageBox.Show("Package added successfully!", "Success",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error adding package: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvPackages.CurrentRow == null || !dgvPackages.Columns.Contains("PackageID"))
            {
                MessageBox.Show("Please select a package to edit.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvPackages.CurrentRow.Cells["PackageID"].Value);
            string oldName = dgvPackages.CurrentRow.Cells["PackageName"].Value?.ToString() ?? "";
            string oldPrice = dgvPackages.CurrentRow.Cells["Price"].Value?.ToString() ?? "";

            string name = Prompt.ShowDialog("Edit package name:", "Edit Package", oldName);
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Package name cannot be empty.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string priceStr = Prompt.ShowDialog("Edit price:", "Edit Package", oldPrice);
            if (!decimal.TryParse(priceStr, out decimal price) || price < 0)
            {
                MessageBox.Show("Please enter a valid positive price.", "Validation Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("UPDATE Packages SET PackageName = @name, Price = @price WHERE PackageID = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", name.Trim());
                        cmd.Parameters.AddWithValue("@price", price);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }
                }

                LoadPackages();
                DataUpdateNotifier.NotifyPackagesUpdated(); // NEW: Notify other forms
                MessageBox.Show("Package updated successfully!", "Success",
                              MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error updating package: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            LoadPackages();
            DataUpdateNotifier.NotifyPackagesUpdated();
            MessageBox.Show("Packages list refreshed and all forms updated.", "Update Complete",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvPackages.CurrentRow == null || !dgvPackages.Columns.Contains("PackageID"))
            {
                MessageBox.Show("Please select a package to delete.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int id = Convert.ToInt32(dgvPackages.CurrentRow.Cells["PackageID"].Value);
            string name = dgvPackages.CurrentRow.Cells["PackageName"].Value?.ToString() ?? "this package";

            // Check if package is being used in any reservations
            if (IsPackageInUse(id))
            {
                MessageBox.Show($"Cannot delete '{name}' because it is currently assigned to one or more reservations.\n\nPlease update those reservations first.",
                              "Package In Use", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to delete '{name}'?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    {
                        using (var cmd = new SQLiteCommand("DELETE FROM Packages WHERE PackageID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", id);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadPackages();
                    DataUpdateNotifier.NotifyPackagesUpdated(); // NEW: Notify other forms
                    MessageBox.Show("Package deleted successfully!", "Success",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error deleting package: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool IsPackageInUse(int packageId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Reservations WHERE PackageID = @packageId", conn))
                    {
                        cmd.Parameters.AddWithValue("@packageId", packageId);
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
            dgvPackages.ClearSelection();
            if (dgvPackages.Rows.Count > 0)
                dgvPackages.FirstDisplayedScrollingRowIndex = 0;
        }

        private void dgvPackages_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            if (dgvPackages.Columns[e.ColumnIndex].Name == "Price" && e.Value != null)
            {
                if (decimal.TryParse(e.Value.ToString(), out decimal price))
                {
                    e.Value = price.ToString("₱#,##0.00");
                    e.FormattingApplied = true;
                }
            }
        }

        private void dgvPackages_SelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection = dgvPackages.CurrentRow != null;
            btnEdit.Enabled = hasSelection;
            btnDelete.Enabled = hasSelection;
        }

        private void dgvPackages_RowPrePaint(object sender, DataGridViewRowPrePaintEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvPackages.Rows.Count) return;

            var row = dgvPackages.Rows[e.RowIndex];
            if (row.Cells["Price"].Value != null)
            {
                if (decimal.TryParse(row.Cells["Price"].Value.ToString(), out decimal price))
                {
                    if (price >= 500)
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(255, 255, 200);
                        row.DefaultCellStyle.Font = new Font(dgvPackages.Font, FontStyle.Bold);
                        row.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 220, 180);
                    }
                }
            }
        }

        private void dgvPackages_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                btnEdit.PerformClick();
            }
        }
    }
}