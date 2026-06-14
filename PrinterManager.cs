using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows.Forms;

namespace JelosBarbershopSystem
{
    public static class PrinterManager
    {
        private static Dictionary<string, object> printerSettings = new Dictionary<string, object>();
        private static bool isInitialized = false;

        // Static constructor ensures early initialization
        static PrinterManager()
        {
            Initialize();
        }

        // Initialize printer settings
        public static void Initialize()
        {
            if (isInitialized) return;

            try
            {
                Console.WriteLine("Initializing PrinterManager...");

                // Ensure Database is initialized first
                if (!Database.isInitialized)
                {
                    Console.WriteLine("Database not initialized. Initializing Database...");
                    Database.Initialize();
                }

                // Load saved printer settings from Database class
                LoadPrinterSettings();
                isInitialized = true;

                Console.WriteLine($"PrinterManager initialized. Printer: {GetPrinterName()}, Copies: {GetCopies()}, PaperWidth: {GetPaperWidth()}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error initializing PrinterManager: {ex.Message}");
                // Set defaults
                printerSettings = new Dictionary<string, object>
                {
                    { "PrinterName", "" },
                    { "Copies", 1 },
                    { "PaperWidth", 57 } // Default to 57mm for POS thermal printer
                };
                isInitialized = true;
            }
        }

        // Load printer settings from database
        public static void LoadPrinterSettings()
        {
            try
            {
                Console.WriteLine("Loading printer settings from database...");

                // Use Database class to get all printer settings
                printerSettings = Database.GetPrinterSettings();

                Console.WriteLine($"Raw settings from DB: Printer={printerSettings["PrinterName"]}, Copies={printerSettings["Copies"]}, PaperWidth={printerSettings["PaperWidth"]}");

                // Validate and fix settings
                ValidatePrinterSettings();

                Console.WriteLine($"Validated settings: Printer={GetPrinterName()}, Copies={GetCopies()}, PaperWidth={GetPaperWidth()}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading printer settings: {ex.Message}");
                // Set defaults for receipt printer
                printerSettings = new Dictionary<string, object>
                {
                    { "PrinterName", "" },
                    { "Copies", 1 },
                    { "PaperWidth", 57 } // Default to 57mm for POS thermal printer
                };
            }
        }

        private static void ValidatePrinterSettings()
        {
            Console.WriteLine("Validating printer settings...");

            // Ensure valid copies (1-5)
            if (!printerSettings.ContainsKey("Copies"))
            {
                printerSettings["Copies"] = 1;
                Console.WriteLine("Copies not found, setting to default: 1");
            }
            else
            {
                int copies = Convert.ToInt32(printerSettings["Copies"]);
                if (copies < 1) copies = 1;
                if (copies > 5) copies = 5;
                printerSettings["Copies"] = copies;
                Console.WriteLine($"Copies validated: {copies}");
            }

            // Ensure valid paper width (57mm for POS thermal printer)
            if (!printerSettings.ContainsKey("PaperWidth"))
            {
                printerSettings["PaperWidth"] = 57;
                Console.WriteLine("PaperWidth not found, setting to default: 57mm");
            }
            else
            {
                int width = Convert.ToInt32(printerSettings["PaperWidth"]);
                // For POS thermal printers, we only use 57mm
                if (width != 57)
                {
                    printerSettings["PaperWidth"] = 57;
                    Console.WriteLine($"PaperWidth {width}mm invalid for POS, setting to 57mm");
                }
                else
                {
                    Console.WriteLine($"PaperWidth validated: {width}mm");
                }
            }

            // Check if printer name exists
            if (!printerSettings.ContainsKey("PrinterName"))
            {
                printerSettings["PrinterName"] = "";
                Console.WriteLine("PrinterName not found, setting to empty");
            }
            else
            {
                string printerName = printerSettings["PrinterName"].ToString();
                Console.WriteLine($"PrinterName found: {printerName}");
            }

            // Check if saved printer still exists
            string printerNameToCheck = GetPrinterName();
            if (!string.IsNullOrEmpty(printerNameToCheck))
            {
                bool available = IsPrinterAvailable(printerNameToCheck);
                Console.WriteLine($"Printer '{printerNameToCheck}' is {(available ? "available" : "not available")}");
            }
        }

        // Save printer settings to database
        public static void SavePrinterSettings(string printerName, int copies = 1, int paperWidth = 57)
        {
            try
            {
                Console.WriteLine($"Saving printer settings: Printer={printerName}, Copies={copies}, PaperWidth={paperWidth}mm");

                // Validate copies
                if (copies < 1) copies = 1;
                if (copies > 5) copies = 5;

                // For POS thermal printer, force 57mm
                if (paperWidth != 57)
                {
                    paperWidth = 57;
                    Console.WriteLine($"POS thermal printer only supports 57mm paper. Setting to 57mm.");
                }

                // Save to database
                Database.SavePrinterSettings(printerName, copies, paperWidth);

                // Update local cache
                printerSettings["PrinterName"] = printerName;
                printerSettings["Copies"] = copies;
                printerSettings["PaperWidth"] = paperWidth;

                // Verify the save
                var savedSettings = Database.GetPrinterSettings();
                Console.WriteLine($"Verified save - Printer: {savedSettings["PrinterName"]}, Copies: {savedSettings["Copies"]}, PaperWidth: {savedSettings["PaperWidth"]}mm");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving printer settings: {ex.Message}");
                MessageBox.Show($"Error saving printer settings: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Reload settings from database
        public static void ReloadSettings()
        {
            Console.WriteLine("Reloading printer settings...");
            isInitialized = false;
            Initialize();
        }

        // Get current printer name
        public static string GetPrinterName()
        {
            if (!printerSettings.ContainsKey("PrinterName"))
            {
                return "";
            }

            string printerName = printerSettings["PrinterName"]?.ToString() ?? "";
            return printerName;
        }

        // Get copies count
        public static int GetCopies()
        {
            if (!printerSettings.ContainsKey("Copies"))
                return 1;

            try
            {
                int copies = Convert.ToInt32(printerSettings["Copies"]);
                if (copies < 1) copies = 1;
                if (copies > 5) copies = 5;
                return copies;
            }
            catch
            {
                return 1;
            }
        }

        // Get paper width - always 57mm for POS thermal printer
        public static int GetPaperWidth()
        {
            return 57; // Always return 57mm for POS thermal printer
        }

        // Get paper width description
        public static string GetPaperWidthDescription()
        {
            return "57mm (POS Thermal Paper)";
        }

        // Set printer name (for backward compatibility)
        public static void SetPrinterName(string name)
        {
            SavePrinterSettings(name, GetCopies(), GetPaperWidth());
        }

        // Get all available printers
        public static List<string> GetAvailablePrinters()
        {
            var printers = new List<string>();

            try
            {
                Console.WriteLine("Getting installed printers...");
                foreach (string printer in PrinterSettings.InstalledPrinters)
                {
                    printers.Add(printer);
                    Console.WriteLine($"  Found printer: {printer}");
                }

                Console.WriteLine($"Total printers found: {printers.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting printers: {ex.Message}");
            }

            return printers.OrderBy(p => p).ToList();
        }

        // Get available printers with types
        public static List<PrinterInfo> GetAvailablePrintersWithInfo()
        {
            var printers = new List<PrinterInfo>();

            try
            {
                foreach (string printerName in PrinterSettings.InstalledPrinters)
                {
                    var printerInfo = new PrinterInfo
                    {
                        Name = printerName,
                        IsReceiptPrinter = IsReceiptPrinter(printerName),
                        IsDefault = printerName == GetDefaultPrinterName()
                    };
                    printers.Add(printerInfo);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error getting printers: {ex.Message}");
            }

            return printers.OrderBy(p => p.Name).ToList();
        }

        private static bool IsReceiptPrinter(string printerName)
        {
            string lowerName = printerName.ToLower();
            return lowerName.Contains("pos") ||
                   lowerName.Contains("receipt") ||
                   lowerName.Contains("thermal") ||
                   lowerName.Contains("57mm") ||
                   lowerName.Contains("tm-") ||
                   lowerName.Contains("star") ||
                   lowerName.Contains("bixolon") ||
                   lowerName.Contains("epson");
        }

        private static string GetDefaultPrinterName()
        {
            try
            {
                return new PrintDocument().PrinterSettings.PrinterName;
            }
            catch
            {
                return "";
            }
        }

        // Test printer
        public static bool TestPrinter(string printerNameToTest = null)
        {
            string printer = printerNameToTest ?? GetPrinterName();

            if (string.IsNullOrEmpty(printer))
            {
                MessageBox.Show("No printer selected!", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!IsPrinterAvailable(printer))
            {
                MessageBox.Show($"Printer '{printer}' is not available!", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            try
            {
                Console.WriteLine($"Testing printer: {printer}");

                var pd = new PrintDocument();
                pd.PrinterSettings.PrinterName = printer;
                pd.PrinterSettings.Copies = (short)GetCopies();

                // Set paper size to 57mm
                int paperWidth = GetPaperWidth(); // 57mm
                int dpi = 203; // Standard thermal printer DPI
                int paperWidthInTenthsOfInch = (int)(paperWidth * 100 / 25.4); // mm to 1/10 inch

                Console.WriteLine($"Paper width: {paperWidth}mm, DPI: {dpi}, Width in 1/10 inch: {paperWidthInTenthsOfInch}");

                pd.DefaultPageSettings.PaperSize = new PaperSize("Custom", paperWidthInTenthsOfInch, 1000);

                pd.PrintPage += (sender, e) =>
                {
                    // For 57mm paper with 1mm margins
                    float paperWidthMM = 57f;
                    float marginMM = 1f;
                    float usableWidthMM = paperWidthMM - (marginMM * 2);

                    float mmPerInch = 25.4f;
                    float marginPixels = marginMM * dpi / mmPerInch;
                    float usableWidthPixels = usableWidthMM * dpi / mmPerInch;

                    float x = marginPixels;
                    float y = marginPixels;

                    Font fontHeader = new Font("Courier New", 11, FontStyle.Bold);
                    Font fontNormal = new Font("Courier New", 8, FontStyle.Regular);

                    // Draw test content
                    e.Graphics.DrawString("JELO'S BARBERSHOP", fontHeader, Brushes.Black, x, y);
                    y += 20;

                    e.Graphics.DrawString("PRINTER TEST", new Font("Courier New", 9, FontStyle.Bold), Brushes.Black, x, y);
                    y += 15;

                    // Draw divider
                    e.Graphics.DrawString(new string('-', 24), fontNormal, Brushes.Black, x, y);
                    y += 15;

                    e.Graphics.DrawString($"Printer: {printer}", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString($"Status: ✓ CONNECTED", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString($"Paper: 57mm Thermal", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString($"Date: {DateTime.Now:yyyy-MM-dd}", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString($"Time: {DateTime.Now:HH:mm:ss}", fontNormal, Brushes.Black, x, y);
                    y += 15;

                    e.Graphics.DrawString(new string('-', 24), fontNormal, Brushes.Black, x, y);
                    y += 15;

                    e.Graphics.DrawString("If you can read this text", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString("clearly and it fits within", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString("the paper width, printer is", fontNormal, Brushes.Black, x, y);
                    y += 12;
                    e.Graphics.DrawString("configured correctly.", fontNormal, Brushes.Black, x, y);
                };

                pd.Print();
                Console.WriteLine("Test print successful");
                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Print test failed: {ex.Message}");
                MessageBox.Show($"Print test failed:\n\n{ex.Message}", "Print Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Check if printer is available
        public static bool IsPrinterAvailable(string printerNameToCheck = null)
        {
            string printer = printerNameToCheck ?? GetPrinterName();

            if (string.IsNullOrEmpty(printer))
                return false;

            try
            {
                return PrinterSettings.InstalledPrinters
                    .Cast<string>()
                    .Any(p => p.Equals(printer, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        // Get printer status
        public static string GetPrinterStatus()
        {
            string printer = GetPrinterName();

            if (string.IsNullOrEmpty(printer))
                return "✗ No printer configured";

            if (IsPrinterAvailable())
                return $"✓ {printer}\nPaper: {GetPaperWidthDescription()}";
            else
                return $"✗ {printer} (Not Found)";
        }

        // Get all printer settings
        public static Dictionary<string, object> GetPrinterSettings()
        {
            return new Dictionary<string, object>(printerSettings);
        }

        // Reset to default printer
        public static void ResetToDefault()
        {
            try
            {
                Console.WriteLine("Resetting to default printer...");

                var printers = GetAvailablePrinters();
                if (printers.Count > 0)
                {
                    // Try to find a receipt printer first
                    string defaultPrinter = printers.FirstOrDefault(p => IsReceiptPrinter(p));
                    if (defaultPrinter == null && printers.Count > 0)
                    {
                        defaultPrinter = printers[0];
                    }

                    if (defaultPrinter != null)
                    {
                        Console.WriteLine($"Setting default printer to: {defaultPrinter}");
                        SavePrinterSettings(defaultPrinter);

                        MessageBox.Show($"Printer reset to: {defaultPrinter}", "Printer Reset",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                else
                {
                    MessageBox.Show("No printers found on this system!", "Error",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error resetting printer: {ex.Message}");
            }
        }

        // Print receipt
        public static bool PrintReceipt(string receiptContent)
        {
            string printer = GetPrinterName();

            if (string.IsNullOrEmpty(printer))
            {
                MessageBox.Show("No printer configured!", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!IsPrinterAvailable(printer))
            {
                MessageBox.Show($"Printer '{printer}' is not available!", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            try
            {
                var pd = new PrintDocument();
                pd.PrinterSettings.PrinterName = printer;
                pd.PrinterSettings.Copies = (short)GetCopies();

                // Set paper size to 57mm
                int paperWidth = GetPaperWidth();
                int paperWidthInTenthsOfInch = (int)(paperWidth * 100 / 25.4);
                pd.DefaultPageSettings.PaperSize = new PaperSize("Custom", paperWidthInTenthsOfInch, 1000);

                pd.PrintPage += (sender, e) =>
                {
                    // For 57mm paper with 5mm margins
                    float paperWidthMM = 57f;
                    float marginMM = 1f;
                    float usableWidthMM = paperWidthMM - (marginMM * 2);

                    float dpi = 203f;
                    float mmPerInch = 25.4f;
                    float marginPixels = marginMM * dpi / mmPerInch;
                    float usableWidthPixels = usableWidthMM * dpi / mmPerInch;

                    float x = marginPixels;
                    float y = marginPixels;

                    Font font = new Font("Courier New", 8, FontStyle.Regular);

                    string[] lines = receiptContent.Split('\n');
                    foreach (string line in lines)
                    {
                        e.Graphics.DrawString(line, font, Brushes.Black, x, y);
                        y += 12;
                    }
                };

                pd.Print();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Print failed: {ex.Message}", "Print Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // Debug method to show current settings
        public static void DebugSettings()
        {
            Console.WriteLine("=== PrinterManager Debug Info ===");
            Console.WriteLine($"Initialized: {isInitialized}");
            Console.WriteLine($"Printer Name: {GetPrinterName()}");
            Console.WriteLine($"Copies: {GetCopies()}");
            Console.WriteLine($"Paper Width: {GetPaperWidth()}mm");
            Console.WriteLine($"Paper Description: {GetPaperWidthDescription()}");
            Console.WriteLine($"Printer Available: {IsPrinterAvailable()}");

            Console.WriteLine("Raw settings dictionary:");
            foreach (var kvp in printerSettings)
            {
                Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
            }
            Console.WriteLine("================================");
        }
    }

    // Helper class for printer information
    public class PrinterInfo
    {
        public string Name { get; set; }
        public bool IsReceiptPrinter { get; set; }
        public bool IsDefault { get; set; }

        public override string ToString()
        {
            string prefix = IsReceiptPrinter ? "POS: " : "Printer: ";
            return $"{prefix}{Name} {(IsDefault ? "(Default)" : "")}";
        }
    }
}