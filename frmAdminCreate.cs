using System;
using System.Drawing;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public partial class frmAdminCreate : Form
    {
        public AdminAccount AdminAccount { get; private set; }
        public string ResetCode { get; private set; }

        private TextBox txtUsername;
        private TextBox txtPassword;
        private TextBox txtConfirmPassword;
        private Label lblError;
        private Random random;

        public frmAdminCreate()
        {
            random = new Random();
            GenerateResetCode();
            BuildForm();
        }

        private void frmAdminCreate_Load(object sender, EventArgs e)
        {

        }

        private void BuildForm()
        {
            this.Text = "Create Admin Account";
            this.Size = new Size(400, 350);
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
            lblTitle.Text = "Create Admin Account";
            lblTitle.Font = new Font("Arial", 14, FontStyle.Bold);
            lblTitle.Location = new Point(100, yPos);
            lblTitle.Size = new Size(200, 30);
            lblTitle.TextAlign = ContentAlignment.MiddleCenter;
            this.Controls.Add(lblTitle);

            yPos += 50;

            // Username
            Label lblUser = new Label();
            lblUser.Text = "Username (max 10 letters):";
            lblUser.Location = new Point(50, yPos);
            lblUser.Size = new Size(200, 20);
            this.Controls.Add(lblUser);

            txtUsername = new TextBox();
            txtUsername.Location = new Point(50, yPos + 25);
            txtUsername.Size = new Size(200, 20);
            txtUsername.MaxLength = 10;
            this.Controls.Add(txtUsername);

            yPos += 60;

            // Password
            Label lblPass = new Label();
            lblPass.Text = "Password (max 10 chars):";
            lblPass.Location = new Point(50, yPos);
            lblPass.Size = new Size(200, 20);
            this.Controls.Add(lblPass);

            txtPassword = new TextBox();
            txtPassword.Location = new Point(50, yPos + 25);
            txtPassword.Size = new Size(200, 20);
            txtPassword.PasswordChar = '*';
            txtPassword.MaxLength = 10;
            this.Controls.Add(txtPassword);

            yPos += 60;

            // Confirm Password
            Label lblConfirm = new Label();
            lblConfirm.Text = "Confirm Password:";
            lblConfirm.Location = new Point(50, yPos);
            lblConfirm.Size = new Size(200, 20);
            this.Controls.Add(lblConfirm);

            txtConfirmPassword = new TextBox();
            txtConfirmPassword.Location = new Point(50, yPos + 25);
            txtConfirmPassword.Size = new Size(200, 20);
            txtConfirmPassword.PasswordChar = '*';
            txtConfirmPassword.MaxLength = 10;
            this.Controls.Add(txtConfirmPassword);

            yPos += 60;

            // Error label
            lblError = new Label();
            lblError.Location = new Point(50, yPos);
            lblError.Size = new Size(300, 20);
            lblError.ForeColor = Color.Red;
            this.Controls.Add(lblError);

            yPos += 30;

            // Register button
            Button btnRegister = new Button();
            btnRegister.Text = "Register";
            btnRegister.Location = new Point(150, yPos);
            btnRegister.Size = new Size(100, 30);
            btnRegister.Click += BtnRegister_Click;
            this.Controls.Add(btnRegister);
        }

        private void GenerateResetCode()
        {
            ResetCode = random.Next(1000, 10000).ToString();
        }

        private void BtnRegister_Click(object sender, EventArgs e)
        {
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPassword.Text;

            // Validation
            if (string.IsNullOrEmpty(username))
            {
                lblError.Text = "Username is required!";
                return;
            }

            if (!Regex.IsMatch(username, "^[a-zA-Z]{1,10}$"))
            {
                lblError.Text = "Username: 1-10 letters only (A-Z, a-z)!";
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                lblError.Text = "Password is required!";
                return;
            }

            if (!Regex.IsMatch(password, "^[a-zA-Z0-9]{1,10}$"))
            {
                lblError.Text = "Password: 1-10 chars (A-Z, a-z, 0-9)!";
                return;
            }

            if (password != confirmPassword)
            {
                lblError.Text = "Passwords do not match!";
                return;
            }

            // Hash the password before storing
            var (hash, salt) = PasswordHasher.HashPassword(password);

            // Create admin account with hashed password
            AdminAccount = new AdminAccount
            {
                Username = username,
                PasswordHash = hash + ":" + salt, // Store hash and salt together
                ResetCode = ResetCode,
                IsLocked = false,
                FailedAttempts = 0
            };

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}