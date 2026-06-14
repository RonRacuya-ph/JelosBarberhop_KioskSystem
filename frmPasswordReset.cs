using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class frmPasswordReset : Form
    {
        public string NewPassword { get; private set; }

        private TextBox txtNewPassword;
        private TextBox txtConfirmPassword;
        private Label lblError;
        private Button btnSubmit;
        private Button btnCancel;

        public frmPasswordReset()
        {
            BuildForm();
        }

        private void BuildForm()
        {
            this.Text = "Reset Password";
            this.Size = new Size(400, 320); // Increased size
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;

            AddControls();
        }

        private void AddControls()
        {
            int yPos = 20;

            // Title
            Label lblTitle = new Label();
            lblTitle.Text = "Set New Password";
            lblTitle.Font = new Font("Arial", 12, FontStyle.Bold);
            lblTitle.Location = new Point(100, yPos);
            lblTitle.Size = new Size(200, 30);
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(lblTitle);

            yPos += 50;

            // New Password
            Label lblNew = new Label();
            lblNew.Text = "New Password (max 10 chars):";
            lblNew.Location = new Point(50, yPos);
            lblNew.Size = new Size(300, 20);
            this.Controls.Add(lblNew);

            txtNewPassword = new TextBox();
            txtNewPassword.Location = new Point(50, yPos + 25);
            txtNewPassword.Size = new Size(300, 25);
            txtNewPassword.PasswordChar = '*';
            txtNewPassword.MaxLength = 10;
            this.Controls.Add(txtNewPassword);

            yPos += 60;

            // Confirm Password
            Label lblConfirm = new Label();
            lblConfirm.Text = "Confirm New Password:";
            lblConfirm.Location = new Point(50, yPos);
            lblConfirm.Size = new Size(300, 20);
            this.Controls.Add(lblConfirm);

            txtConfirmPassword = new TextBox();
            txtConfirmPassword.Location = new Point(50, yPos + 25);
            txtConfirmPassword.Size = new Size(300, 25);
            txtConfirmPassword.PasswordChar = '*';
            txtConfirmPassword.MaxLength = 10;
            this.Controls.Add(txtConfirmPassword);

            yPos += 60;

            // Error label
            lblError = new Label();
            lblError.Location = new Point(50, yPos);
            lblError.Size = new Size(300, 25);
            lblError.ForeColor = Color.Red;
            this.Controls.Add(lblError);

            yPos += 40;

            // Buttons container
            Panel buttonPanel = new Panel();
            buttonPanel.Location = new Point(50, yPos);
            buttonPanel.Size = new Size(300, 40);

            // Submit button
            btnSubmit = new Button();
            btnSubmit.Text = "Submit";
            btnSubmit.Location = new Point(50, 5);
            btnSubmit.Size = new Size(100, 30);
            btnSubmit.Click += BtnSubmit_Click;
            buttonPanel.Controls.Add(btnSubmit);

            // Cancel button
            btnCancel = new Button();
            btnCancel.Text = "Cancel";
            btnCancel.Location = new Point(170, 5);
            btnCancel.Size = new Size(100, 30);
            btnCancel.Click += BtnCancel_Click;
            buttonPanel.Controls.Add(btnCancel);

            this.Controls.Add(buttonPanel);
        }

        private void BtnSubmit_Click(object sender, EventArgs e)
        {
            string newPassword = txtNewPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            // Validation
            if (string.IsNullOrEmpty(newPassword))
            {
                lblError.Text = "Password is required!";
                return;
            }

            if (!Regex.IsMatch(newPassword, "^[a-zA-Z0-9]{1,10}$"))
            {
                lblError.Text = "Password: 1-10 chars (A-Z, a-z, 0-9)!";
                return;
            }

            if (newPassword != confirmPassword)
            {
                lblError.Text = "Passwords do not match!";
                return;
            }

            NewPassword = newPassword;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnCancel_Click(object sender, EventArgs e)
        {
            this.DialogResult = DialogResult.Cancel;
            this.Close();
        }

        private void frmPasswordReset_Load(object sender, EventArgs e)
        {
            // Set focus to first field
            txtNewPassword.Focus();
        }
    }
}