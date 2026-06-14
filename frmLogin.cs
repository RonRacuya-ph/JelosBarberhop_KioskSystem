using Newtonsoft.Json;
using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class frmLogin : Form
    {
        private const string ACCOUNT_FILE = "admin_account.json";
        private const int MAX_ATTEMPTS = 5;
        private int failedAttempts = 0;
        private bool resetPasswordMode = false;
        private AdminAccount currentAdminAccount;

        public frmLogin()
        {
            InitializeComponent();
            InitializeFormState();
        }

        private void InitializeFormState()
        {
            // Set reset code textbox properties
            txtResetCode.MaxLength = 4;
            txtResetCode.Visible = false;

            // Hide reset controls initially
            lblResetCode.Visible = false;
            btnSubmitReset.Visible = false;
            btnCancelReset.Visible = false;
            btnResetPassword.Visible = false;
        }

        private void frmLogin_Load(object sender, EventArgs e)
        {
            // Load the admin account when form loads
            currentAdminAccount = LoadAdminAccount();

            if (currentAdminAccount == null)
            {
                // This should not happen if Program.cs is working correctly
                MessageBox.Show("Admin account not found. Please restart the application.",
                    "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Application.Exit();
            }
        }

        private AdminAccount LoadAdminAccount()
        {
            try
            {
                if (File.Exists(ACCOUNT_FILE))
                {
                    string json = File.ReadAllText(ACCOUNT_FILE);
                    return JsonConvert.DeserializeObject<AdminAccount>(json);
                }
                else
                {
                    // This should not happen - admin account should be created in Program.cs
                    return null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading account: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
        }

        private void SaveAdminAccount(AdminAccount account)
        {
            try
            {
                string json = JsonConvert.SerializeObject(account, Formatting.Indented);
                File.WriteAllText(ACCOUNT_FILE, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving account: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Helper method to verify password using hashing
        private bool VerifyPassword(string password, string storedPasswordData)
        {
            try
            {
                // PasswordHash is stored as "hash:salt"
                string[] parts = storedPasswordData.Split(':');
                if (parts.Length != 2) return false;

                string storedHash = parts[0];
                string salt = parts[1];

                return PasswordHasher.VerifyPassword(password, storedHash, salt);
            }
            catch
            {
                return false;
            }
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (resetPasswordMode)
            {
                HandleResetPassword();
                return;
            }

            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();

            if (currentAdminAccount == null)
            {
                lblError.Text = "Account not found. Please restart the application.";
                lblError.ForeColor = Color.Red;
                return;
            }

            // Check if account is locked
            if (currentAdminAccount.IsLocked)
            {
                lblError.Text = "Account is locked. Please reset password.";
                lblError.ForeColor = Color.Red;
                ShowResetPasswordOption();
                return;
            }

            // Verify password using hashing
            bool isPasswordValid = VerifyPassword(password, currentAdminAccount.PasswordHash);

            // Check credentials
            if (username == currentAdminAccount.Username && isPasswordValid)
            {
                // Reset failed attempts on successful login
                currentAdminAccount.FailedAttempts = 0;
                currentAdminAccount.IsLocked = false;
                SaveAdminAccount(currentAdminAccount);

                lblError.Text = "";
                LoginSuccessful();


            }
            else
            {
                failedAttempts++;
                currentAdminAccount.FailedAttempts = failedAttempts;

                if (failedAttempts >= MAX_ATTEMPTS)
                {
                    currentAdminAccount.IsLocked = true;
                    lblError.Text = $"Account locked after {MAX_ATTEMPTS} failed attempts!";
                    ShowResetPasswordOption();
                }
                else
                {
                    lblError.Text = $"Invalid username/password! Attempts remaining: {MAX_ATTEMPTS - failedAttempts}";
                }

                lblError.ForeColor = Color.Red;
                SaveAdminAccount(currentAdminAccount);

                txtPassword.Clear();
                txtPassword.Focus();
            }
        }

        private void LoginSuccessful()
        {
            // Create shared ucReservations instance
            ucReservations reservationsControl = new ucReservations();

            // Create kiosk form but don't show it yet
            frmKiosk kioskForm = new frmKiosk(reservationsControl);

            // Create admin form and pass references
            frmAdmin admin = new frmAdmin(this, kioskForm, reservationsControl);

            // Setup admin form on first screen
            if (Screen.AllScreens.Length >= 1)
            {
                admin.StartPosition = FormStartPosition.Manual;
                admin.Location = Screen.AllScreens[0].Bounds.Location;
                admin.Size = Screen.AllScreens[0].Bounds.Size;
            }
            admin.WindowState = FormWindowState.Maximized;
            admin.Show();

            // Hide login form after successful login
            this.Hide();
        }

        private void ShowResetPasswordOption()
        {
            btnResetPassword.Visible = true;
            btnLogin.Enabled = false;
        }

        private void btnResetPassword_Click(object sender, EventArgs e)
        {
            resetPasswordMode = true;

            // Hide login controls
            txtUsername.Visible = false;
            txtPassword.Visible = false;
            btnLogin.Visible = false;
            btnResetPassword.Visible = false;

            // Show reset controls
            lblResetCode.Visible = true;
            txtResetCode.Visible = true;
            btnSubmitReset.Visible = true;
            btnCancelReset.Visible = true;

            lblError.Text = "Enter your 4-digit reset code:";
            lblError.ForeColor = Color.Blue;
            txtResetCode.Focus();
        }

        private void HandleResetPassword()
        {
            string resetCode = txtResetCode.Text.Trim();

            if (currentAdminAccount != null && resetCode == currentAdminAccount.ResetCode)
            {
                // Reset password
                using (var resetForm = new frmPasswordReset())
                {
                    if (resetForm.ShowDialog() == DialogResult.OK)
                    {
                        // Hash the new password before saving
                        var (hash, salt) = PasswordHasher.HashPassword(resetForm.NewPassword);

                        // Update password with hash
                        currentAdminAccount.PasswordHash = hash + ":" + salt;
                        currentAdminAccount.IsLocked = false;
                        currentAdminAccount.FailedAttempts = 0;
                        SaveAdminAccount(currentAdminAccount);

                        MessageBox.Show("Password reset successful!", "Success",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);

                        // Return to login form
                        ResetLoginForm();
                    }
                }
            }
            else
            {
                lblError.Text = "Invalid reset code!";
                lblError.ForeColor = Color.Red;
                txtResetCode.Clear();
                txtResetCode.Focus();
            }
        }

        private void ResetLoginForm()
        {
            resetPasswordMode = false;
            failedAttempts = 0;

            // Show login controls
            txtUsername.Visible = true;
            txtPassword.Visible = true;
            btnLogin.Visible = true;

            // Hide reset controls
            lblResetCode.Visible = false;
            txtResetCode.Visible = false;
            btnSubmitReset.Visible = false;
            btnCancelReset.Visible = false;
            btnResetPassword.Visible = false;

            txtUsername.Clear();
            txtPassword.Clear();
            lblError.Text = "";
            txtUsername.Focus();
            btnLogin.Enabled = true;
        }

        public void ClearLoginFields()
        {
            txtUsername.Clear();
            txtPassword.Clear();
            lblError.Text = "";
        }

        private void btnSubmitReset_Click(object sender, EventArgs e)
        {
            HandleResetPassword();
        }

        private void btnCancelReset_Click(object sender, EventArgs e)
        {
            ResetLoginForm();
        }

        // Empty event handlers for designer-generated events
        private void pnlLogin_Paint(object sender, PaintEventArgs e) { }
        private void txtResetCode_TextChanged(object sender, EventArgs e) { }
        private void lblResetCode_Click(object sender, EventArgs e) { }
    }
}