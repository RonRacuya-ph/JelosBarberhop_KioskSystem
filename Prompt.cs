using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    /// <summary>
    /// Provides a simple static class for displaying input dialog boxes
    /// This is a utility class for quickly getting user input without creating custom forms
    /// </summary>
    public static class Prompt
    {
        /// <summary>
        /// Displays a dialog box with a text prompt and returns the user's input
        /// </summary>
        /// <param name="text">The prompt text to display to the user</param>
        /// <param name="caption">The title/caption of the dialog window</param>
        /// <param name="defaultValue">Optional default value to pre-populate in the text box</param>
        /// <returns>
        /// The text entered by the user if OK is clicked, 
        /// or the defaultValue if Cancel is clicked or dialog is closed
        /// </returns>
        /// <example>
        /// string userName = Prompt.ShowDialog("Enter your name:", "User Input", "John Doe");
        /// </example>
        public static string ShowDialog(string text, string caption, string defaultValue = "")
        {
            // Create a new form instance for the dialog
            Form prompt = new Form()
            {
                Width = 400,              // Fixed width for consistent appearance
                Height = 180,             // Fixed height for compact dialog
                FormBorderStyle = FormBorderStyle.FixedDialog,  // Prevents resizing
                Text = caption,           // Set window title
                StartPosition = FormStartPosition.CenterScreen  // Center on screen
            };

            // Create the prompt label
            Label textLabel = new Label()
            {
                Left = 20,
                Top = 20,
                Text = text,
                Width = 340  // Width to fit within form with padding
            };

            // Create the input text box with optional default value
            TextBox textBox = new TextBox()
            {
                Left = 20,
                Top = 50,
                Width = 340,
                Text = defaultValue  // Pre-populate with default value if provided
            };

            // Create the OK button
            Button confirmation = new Button()
            {
                Text = "OK",
                Left = 270,     // Positioned on the right side
                Width = 90,     // Standard button width
                Top = 80,
                DialogResult = DialogResult.OK  // Sets dialog result when clicked
            };

            // Add all controls to the form
            prompt.Controls.Add(textLabel);
            prompt.Controls.Add(textBox);
            prompt.Controls.Add(confirmation);

            // Set the OK button as the accept button (triggered by Enter key)
            prompt.AcceptButton = confirmation;

            // Show the dialog and return the result
            // If OK is clicked, return the text from the text box
            // If Cancel is clicked or dialog is closed, return the original default value
            return prompt.ShowDialog() == DialogResult.OK ? textBox.Text : defaultValue;
        }
    }
}