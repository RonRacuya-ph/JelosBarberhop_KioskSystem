using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class ucBarbers : UserControl
    {
        private readonly List<string> Specialties = new List<string>
        {
            "Haircut",
            "Hair Styling",
            "Manicurist/Pedicurist",
            "Hair Treatment",
            "All Services"
        };

        public ucBarbers()
        {
            InitializeComponent();
        }

        private void ucBarbers_Load(object sender, EventArgs e)
        {
            LoadBarbers();
        }

        public void LoadBarbers()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var da = new SQLiteDataAdapter("SELECT BarberID, BarberName, ContactNumber, Specialty FROM Barbers ORDER BY BarberName", conn))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        dgvBarbers.DataSource = dt;
                    }
                }

                ConfigureDataGridView();
                dgvBarbers.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading barbers: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ConfigureDataGridView()
        {
            // Hide BarberID column
            if (dgvBarbers.Columns.Contains("BarberID"))
            {
                dgvBarbers.Columns["BarberID"].Visible = false;
            }

            // Configure BarberName column
            if (dgvBarbers.Columns.Contains("BarberName"))
            {
                dgvBarbers.Columns["BarberName"].HeaderText = "Barber Name";
                dgvBarbers.Columns["BarberName"].Width = 200;
            }

            // Configure ContactNumber column
            if (dgvBarbers.Columns.Contains("ContactNumber"))
            {
                dgvBarbers.Columns["ContactNumber"].HeaderText = "Contact Number";
                dgvBarbers.Columns["ContactNumber"].Width = 150;
            }

            // Configure Specialty column
            if (dgvBarbers.Columns.Contains("Specialty"))
            {
                dgvBarbers.Columns["Specialty"].HeaderText = "Specialty";
                dgvBarbers.Columns["Specialty"].Width = 150;
            }

            // Styling
            dgvBarbers.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240);
            dgvBarbers.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 240, 255);
            dgvBarbers.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgvBarbers.EnableHeadersVisualStyles = false;
            dgvBarbers.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(70, 130, 180);
            dgvBarbers.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvBarbers.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            dgvBarbers.ColumnHeadersHeight = 40;
            dgvBarbers.RowTemplate.Height = 35;
            dgvBarbers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            using (var addForm = new Form()
            {
                Text = "Add Barber",
                Size = new Size(400, 250),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblName = new Label() { Text = "Barber Name:", Location = new Point(20, 20), AutoSize = true };
                var txtName = new TextBox() { Location = new Point(150, 20), Width = 200 };

                var lblContact = new Label() { Text = "Contact Number:", Location = new Point(20, 60), AutoSize = true };
                var txtContact = new TextBox() { Location = new Point(150, 60), Width = 200, MaxLength = 11 };
                txtContact.KeyPress += (s, ev) =>
                {
                    if (!char.IsDigit(ev.KeyChar) && !char.IsControl(ev.KeyChar))
                        ev.Handled = true;
                };

                var lblSpecialty = new Label() { Text = "Specialty:", Location = new Point(20, 100), AutoSize = true };
                var cmbSpecialty = new ComboBox() { Location = new Point(150, 100), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
                cmbSpecialty.Items.AddRange(Specialties.ToArray());
                if (cmbSpecialty.Items.Count > 0)
                    cmbSpecialty.SelectedIndex = 0;

                var btnOK = new Button() { Text = "Add", Location = new Point(150, 150), Width = 100 };
                var btnCancel = new Button() { Text = "Cancel", Location = new Point(260, 150), Width = 100 };

                btnOK.Click += (s, ev) =>
                {
                    if (string.IsNullOrWhiteSpace(txtName.Text))
                    {
                        MessageBox.Show("Please enter barber name", "Validation Error",
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtName.Focus();
                        return;
                    }

                    string contact = txtContact.Text.Trim();
                    if (!string.IsNullOrWhiteSpace(contact))
                    {
                        if (contact.Length != 11 || !contact.StartsWith("09") || !System.Text.RegularExpressions.Regex.IsMatch(contact, @"^\d{11}$"))
                        {
                            MessageBox.Show("Contact number must be exactly 11 digits and start with '09'.", "Validation Error",
                                          MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtContact.Focus();
                            return;
                        }
                    }

                    // Check if barber name already exists
                    if (BarberExists(txtName.Text.Trim()))
                    {
                        MessageBox.Show($"A barber named '{txtName.Text.Trim()}' already exists.", "Duplicate Barber",
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtName.Focus();
                        return;
                    }

                    try
                    {
                        using (var conn = Database.GetConnection())
                        {
                            using (var cmd = new SQLiteCommand("INSERT INTO Barbers (BarberName, ContactNumber, Specialty) VALUES (@name, @contact, @specialty)", conn))
                            {
                                cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                                cmd.Parameters.AddWithValue("@contact", txtContact.Text.Trim());
                                cmd.Parameters.AddWithValue("@specialty", cmbSpecialty.SelectedItem?.ToString() ?? "");
                                cmd.ExecuteNonQuery();
                            }
                        }

                        LoadBarbers();
                        DataUpdateNotifier.NotifyBarbersUpdated(); // NEW: Notify other forms
                        MessageBox.Show("Barber added successfully.", "Success",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        addForm.DialogResult = DialogResult.OK;
                        addForm.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error adding barber: {ex.Message}", "Error",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                btnCancel.Click += (s, ev) =>
                {
                    addForm.DialogResult = DialogResult.Cancel;
                    addForm.Close();
                };

                addForm.Controls.AddRange(new Control[] { lblName, txtName, lblContact, txtContact, lblSpecialty, cmbSpecialty, btnOK, btnCancel });
                addForm.AcceptButton = btnOK;
                addForm.CancelButton = btnCancel;
                addForm.ShowDialog();
            }
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            if (dgvBarbers.CurrentRow == null || !dgvBarbers.Columns.Contains("BarberID"))
            {
                MessageBox.Show("Please select a barber to edit.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int barberId = Convert.ToInt32(dgvBarbers.CurrentRow.Cells["BarberID"].Value);
            string oldName = dgvBarbers.CurrentRow.Cells["BarberName"].Value?.ToString() ?? "";
            string oldContact = dgvBarbers.CurrentRow.Cells["ContactNumber"].Value?.ToString() ?? "";
            string oldSpecialty = dgvBarbers.CurrentRow.Cells["Specialty"].Value?.ToString() ?? "";

            using (var editForm = new Form()
            {
                Text = "Edit Barber",
                Size = new Size(400, 250),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                var lblName = new Label() { Text = "Barber Name:", Location = new Point(20, 20), AutoSize = true };
                var txtName = new TextBox() { Location = new Point(150, 20), Width = 200, Text = oldName };

                var lblContact = new Label() { Text = "Contact Number:", Location = new Point(20, 60), AutoSize = true };
                var txtContact = new TextBox() { Location = new Point(150, 60), Width = 200, Text = oldContact, MaxLength = 11 };
                txtContact.KeyPress += (s, ev) =>
                {
                    if (!char.IsDigit(ev.KeyChar) && !char.IsControl(ev.KeyChar))
                        ev.Handled = true;
                };

                var lblSpecialty = new Label() { Text = "Specialty:", Location = new Point(20, 100), AutoSize = true };
                var cmbSpecialty = new ComboBox() { Location = new Point(150, 100), Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
                cmbSpecialty.Items.AddRange(Specialties.ToArray());

                // Set the current specialty
                if (!string.IsNullOrEmpty(oldSpecialty) && Specialties.Contains(oldSpecialty))
                    cmbSpecialty.SelectedItem = oldSpecialty;
                else if (cmbSpecialty.Items.Count > 0)
                    cmbSpecialty.SelectedIndex = 0;

                var btnOK = new Button() { Text = "Save", Location = new Point(150, 150), Width = 100 };
                var btnCancel = new Button() { Text = "Cancel", Location = new Point(260, 150), Width = 100 };

                btnOK.Click += (s, ev) =>
                {
                    if (string.IsNullOrWhiteSpace(txtName.Text))
                    {
                        MessageBox.Show("Please enter barber name", "Validation Error",
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtName.Focus();
                        return;
                    }

                    string contact = txtContact.Text.Trim();
                    if (!string.IsNullOrWhiteSpace(contact))
                    {
                        if (contact.Length != 11 || !contact.StartsWith("09") || !System.Text.RegularExpressions.Regex.IsMatch(contact, @"^\d{11}$"))
                        {
                            MessageBox.Show("Contact number must be exactly 11 digits and start with '09'.", "Validation Error",
                                          MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            txtContact.Focus();
                            return;
                        }
                    }

                    // Check if new name conflicts with another barber (excluding current)
                    if (txtName.Text.Trim() != oldName && BarberExists(txtName.Text.Trim()))
                    {
                        MessageBox.Show($"A barber named '{txtName.Text.Trim()}' already exists.", "Duplicate Barber",
                                      MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        txtName.Focus();
                        return;
                    }

                    try
                    {
                        using (var conn = Database.GetConnection())
                        {
                            using (var cmd = new SQLiteCommand("UPDATE Barbers SET BarberName = @name, ContactNumber = @contact, Specialty = @specialty WHERE BarberID = @id", conn))
                            {
                                cmd.Parameters.AddWithValue("@name", txtName.Text.Trim());
                                cmd.Parameters.AddWithValue("@contact", txtContact.Text.Trim());
                                cmd.Parameters.AddWithValue("@specialty", cmbSpecialty.SelectedItem?.ToString() ?? "");
                                cmd.Parameters.AddWithValue("@id", barberId);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        LoadBarbers();
                        DataUpdateNotifier.NotifyBarbersUpdated(); // NEW: Notify other forms
                        MessageBox.Show("Barber updated successfully.", "Success",
                                      MessageBoxButtons.OK, MessageBoxIcon.Information);
                        editForm.DialogResult = DialogResult.OK;
                        editForm.Close();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Error updating barber: {ex.Message}", "Error",
                                      MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                };

                btnCancel.Click += (s, ev) =>
                {
                    editForm.DialogResult = DialogResult.Cancel;
                    editForm.Close();
                };

                editForm.Controls.AddRange(new Control[] { lblName, txtName, lblContact, txtContact, lblSpecialty, cmbSpecialty, btnOK, btnCancel });
                editForm.AcceptButton = btnOK;
                editForm.CancelButton = btnCancel;
                editForm.ShowDialog();
            }
        }

        private void btnUpdate_Click(object sender, EventArgs e)
        {
            LoadBarbers();
            DataUpdateNotifier.NotifyBarbersUpdated();
            MessageBox.Show("Barbers list refreshed and all forms updated.", "Update Complete",
                          MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvBarbers.CurrentRow == null || !dgvBarbers.Columns.Contains("BarberID"))
            {
                MessageBox.Show("Please select a barber to delete.", "No Selection",
                              MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int barberId = Convert.ToInt32(dgvBarbers.CurrentRow.Cells["BarberID"].Value);
            string barberName = dgvBarbers.CurrentRow.Cells["BarberName"].Value?.ToString() ?? "this barber";

            // Check if barber is assigned to any chair
            if (IsBarberAssignedToChair(barberName))
            {
                MessageBox.Show($"Cannot delete '{barberName}' because they are currently assigned to a chair.\n\nPlease update the chair assignment first.",
                              "Barber Assigned to Chair", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Check if barber has any reservations
            if (BarberHasReservations(barberId))
            {
                MessageBox.Show($"Cannot delete '{barberName}' because they have existing reservations.\n\nPlease update those reservations first.",
                              "Barber Has Reservations", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Are you sure you want to delete '{barberName}'?", "Confirm Delete",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                try
                {
                    using (var conn = Database.GetConnection())
                    {
                        using (var cmd = new SQLiteCommand("DELETE FROM Barbers WHERE BarberID = @id", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", barberId);
                            cmd.ExecuteNonQuery();
                        }
                    }

                    LoadBarbers();
                    DataUpdateNotifier.NotifyBarbersUpdated(); // NEW: Notify other forms
                    MessageBox.Show("Barber deleted successfully.", "Success",
                                  MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Error deleting barber: {ex.Message}", "Error",
                                  MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private bool BarberExists(string barberName)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Barbers WHERE BarberName = @name", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", barberName);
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

        private bool IsBarberAssignedToChair(string barberName)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Chairs WHERE BarberName = @name", conn))
                    {
                        cmd.Parameters.AddWithValue("@name", barberName);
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

        private bool BarberHasReservations(int barberId)
        {
            try
            {
                // Check if barber is referenced in reservations table
                // Note: Your database might need a BarberID column in Reservations
                // or you might need to check by BarberName
                using (var conn = Database.GetConnection())
                {
                    // If you have BarberName in Reservations table, check by name
                    string barberName = GetBarberNameById(barberId);
                    if (!string.IsNullOrEmpty(barberName))
                    {
                        using (var cmd = new SQLiteCommand("SELECT COUNT(*) FROM Reservations WHERE BarberName = @name", conn))
                        {
                            cmd.Parameters.AddWithValue("@name", barberName);
                            var result = cmd.ExecuteScalar();
                            return Convert.ToInt32(result) > 0;
                        }
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        private string GetBarberNameById(int barberId)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    using (var cmd = new SQLiteCommand("SELECT BarberName FROM Barbers WHERE BarberID = @id", conn))
                    {
                        cmd.Parameters.AddWithValue("@id", barberId);
                        var result = cmd.ExecuteScalar();
                        return result?.ToString() ?? "";
                    }
                }
            }
            catch
            {
                return "";
            }
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvBarbers.ClearSelection();
            if (dgvBarbers.Rows.Count > 0)
                dgvBarbers.FirstDisplayedScrollingRowIndex = 0;
        }

        private void dgvBarbers_SelectionChanged(object sender, EventArgs e)
        {
            bool hasSelection = dgvBarbers.CurrentRow != null;
            btnEdit.Enabled = hasSelection;
            btnDelete.Enabled = hasSelection;
        }

        private void dgvBarbers_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0)
            {
                btnEdit.PerformClick();
            }
        }
    }
}