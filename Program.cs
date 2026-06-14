using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    /// <summary>
    /// Main entry point for the Jelos Barbershop System application
    /// This class contains the application startup logic and main method
    /// </summary>
    internal static class Program
    {
        private const string ACCOUNT_FILE = "admin_account.json";

        /// <summary>
        /// The main entry point for the application.
        /// Uses STAThread attribute for COM compatibility (required for Windows Forms)
        /// </summary>
        [STAThread]
        static void Main()
        {
            // === GLOBAL EXCEPTION HANDLERS — catch all silent crashes ===
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            // Enable Windows Forms visual styles for modern UI appearance
            Application.EnableVisualStyles();

            // Set compatible text rendering to false for better text quality
            Application.SetCompatibleTextRenderingDefault(false);

            // Check if admin account exists
            if (!AdminAccountExists())
            {
                // No admin account exists - show admin creation form first
                ShowAdminCreationFirst();
            }
            else
            {
                // Admin account exists - proceed to login
                Application.Run(new frmLogin());
            }
        }

        private static void Application_ThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            try
            {
                MessageBox.Show(
                    $"An unexpected error occurred:\n\n{e.Exception.Message}\n\nThe application will continue running.",
                    "Application Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                // Log to file for debugging
                LogException(e.Exception);
            }
            catch { }
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            try
            {
                var ex = e.ExceptionObject as Exception;
                string message = ex?.Message ?? e.ExceptionObject?.ToString() ?? "Unknown error";

                MessageBox.Show(
                    $"A fatal error occurred:\n\n{message}\n\nThe application will now close.",
                    "Fatal Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                LogException(ex);
            }
            catch { }
        }

        private static void LogException(Exception ex)
        {
            try
            {
                string logPath = Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "error_log.txt");

                string logEntry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex?.GetType().Name}: {ex?.Message}\n{ex?.StackTrace}\n\n";
                File.AppendAllText(logPath, logEntry);
            }
            catch { }
        }

        /// <summary>
        /// Checks if an admin account file exists
        /// </summary>
        private static bool AdminAccountExists()
        {
            return File.Exists(ACCOUNT_FILE);


        }

        /// <summary>
        /// Shows the admin creation form first, then login form
        /// </summary>
        private static void ShowAdminCreationFirst()
        {
            using (var createAdminForm = new frmAdminCreate())
            {
                // Show admin creation form
                if (createAdminForm.ShowDialog() == DialogResult.OK)
                {
                    // Admin account created successfully
                    SaveAdminAccount(createAdminForm.AdminAccount);

                    // Show success message with reset code
                    MessageBox.Show($"Account creation successful!\n\nPlease save this code for password reset: {createAdminForm.AdminAccount.ResetCode}",
                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // Now show the login form
                    Application.Run(new frmLogin());
                }
                else
                {
                    // User cancelled admin creation
                    MessageBox.Show("Admin account creation was cancelled. Application will now exit.",
                        "Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        /// <summary>
        /// Saves the admin account to JSON file
        /// </summary>
        private static void SaveAdminAccount(AdminAccount account)
        {
            try
            {
                string json = Newtonsoft.Json.JsonConvert.SerializeObject(account, Newtonsoft.Json.Formatting.Indented);
                File.WriteAllText(ACCOUNT_FILE, json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error saving admin account: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}