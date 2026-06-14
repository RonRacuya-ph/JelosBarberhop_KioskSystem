using System;
using System.Data;
using System.Data.SQLite;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using System.IO;
using System.Diagnostics;
using System.Globalization; // Add this for proper number formatting

namespace JelosBarbershopSystem
{
    public partial class ucReports : UserControl
    {
        // Constructor: Initializes reports user control and loads data
        public ucReports()
        {
            InitializeComponent();

            // Set initial date values
            dtFrom.Value = DateTime.Now.AddMonths(-1); // Last month
            dtTo.Value = DateTime.Now; // Today

            LoadReports();
            UpdateSummary();
            UpdateDateRangeLabel(); // Initialize date range label

            // Add validation for date pickers
            dtFrom.ValueChanged += DatePicker_ValueChanged;
            dtTo.ValueChanged += DatePicker_ValueChanged;

            // Handle resizing
            this.SizeChanged += (s, e) => {
                if (dgvReports.Columns.Count > 0)
                {
                    AdjustColumnWidths();
                }
            };

            // Rename export button to be more clear
            btnExportExcel.Text = "💾 Export";
        }

        // Form load event: Reloads reports and summary when control is displayed
        private void ucReports_Load(object sender, EventArgs e)
        {
            LoadReports();
            UpdateSummary();
            UpdateDateRangeLabel();
        }

        // Updated btnExportExcel_Click with export options
        private void btnExportExcel_Click(object sender, EventArgs e)
        {
            ShowExportOptions();
        }

        private void ShowExportOptions()
        {
            ContextMenuStrip exportMenu = new ContextMenuStrip();

            ToolStripMenuItem excelItem = new ToolStripMenuItem("📊 Export to Excel (CSV)");
            excelItem.Click += (s, e) => ExportToExcel();
            exportMenu.Items.Add(excelItem);

            ToolStripMenuItem htmlItem = new ToolStripMenuItem("🌐 Export to HTML");
            htmlItem.Click += (s, e) => ExportToHtml();
            exportMenu.Items.Add(htmlItem);

            exportMenu.Show(btnExportExcel, new Point(0, btnExportExcel.Height));
        }

        private void ExportToExcel()
        {
            try
            {
                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "Excel CSV Files (*.csv)|*.csv";
                    saveFileDialog.FilterIndex = 1;
                    saveFileDialog.RestoreDirectory = true;
                    saveFileDialog.FileName = $"Barbershop_Report_{dtFrom.Value:yyyyMMdd}_to_{dtTo.Value:yyyyMMdd}";
                    saveFileDialog.Title = "Export to Excel CSV";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        DataTable dataTable = (DataTable)dgvReports.DataSource;

                        if (dataTable != null && dataTable.Rows.Count > 0)
                        {
                            string filePath = saveFileDialog.FileName;
                            string csvContent = GenerateCsvContent(dataTable);

                            // Write with UTF-8 encoding (Excel compatible)
                            using (StreamWriter writer = new StreamWriter(filePath, false, new UTF8Encoding(true)))
                            {
                                writer.Write(csvContent);
                            }

                            // Ask if user wants to open the file
                            DialogResult result = MessageBox.Show($"Excel (CSV) report successfully exported to:\n{filePath}\n\n" +
                                                                "Would you like to open the file now?",
                                                                "Export Successful",
                                                                MessageBoxButtons.YesNo,
                                                                MessageBoxIcon.Information);

                            if (result == DialogResult.Yes)
                            {
                                Process.Start(filePath);
                            }
                        }
                        else
                        {
                            MessageBox.Show("No data to export!", "Export",
                                          MessageBoxButtons.OK,
                                          MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting to Excel:\n{ex.Message}", "Export Error",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Error);
            }
        }

        private void ExportToHtml()
        {
            try
            {
                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    saveFileDialog.Filter = "HTML Files (*.html)|*.html";
                    saveFileDialog.FilterIndex = 1;
                    saveFileDialog.RestoreDirectory = true;
                    saveFileDialog.FileName = $"Barbershop_Report_{dtFrom.Value:yyyyMMdd}_to_{dtTo.Value:yyyyMMdd}";
                    saveFileDialog.Title = "Export to HTML";

                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        DataTable dataTable = (DataTable)dgvReports.DataSource;

                        if (dataTable != null && dataTable.Rows.Count > 0)
                        {
                            string filePath = saveFileDialog.FileName;
                            string htmlContent = GenerateHtmlContent(dataTable);
                            File.WriteAllText(filePath, htmlContent, Encoding.UTF8);

                            // Ask if user wants to open the file
                            DialogResult result = MessageBox.Show($"HTML report successfully exported to:\n{filePath}\n\n" +
                                                                "Would you like to open the file now?",
                                                                "Export Successful",
                                                                MessageBoxButtons.YesNo,
                                                                MessageBoxIcon.Information);

                            if (result == DialogResult.Yes)
                            {
                                Process.Start(filePath);
                            }
                        }
                        else
                        {
                            MessageBox.Show("No data to export!", "Export",
                                          MessageBoxButtons.OK,
                                          MessageBoxIcon.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting to HTML:\n{ex.Message}", "Export Error",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Error);
            }
        }

        // Load reports: Retrieves all reservation data from database for reporting
        private void LoadReports()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // UPDATED QUERY: Removed QueueNumber
                    string query = @"
                    SELECT 
                        r.ReservationID,
                        r.CustomerName,
                        r.ContactNumber,
                        r.ServiceID,
                        s.ServiceName,
                        r.AddOnIDs,
                        r.PackageID,
                        r.TicketNumber,
                        r.TotalPrice,
                        r.CreatedAt,
                        COALESCE(c.BarberName, r.BarberName, '-') AS BarberName,
                        r.Status
                    FROM Reservations r
                    LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                    LEFT JOIN Chairs c ON r.ChairID = c.ChairID
                    WHERE r.Status = 'Done'
                    AND date(r.CreatedAt) BETWEEN @fromDate AND @toDate
                    ORDER BY r.CreatedAt DESC;";

                    using (var cmd = new SQLiteCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@fromDate", dtFrom.Value.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@toDate", dtTo.Value.ToString("yyyy-MM-dd"));

                        using (var da = new SQLiteDataAdapter(cmd))
                        {
                            DataTable dt = new DataTable();
                            da.Fill(dt);

                            // Add calculated columns
                            dt.Columns.Add("ServiceNameDisplay", typeof(string));
                            dt.Columns.Add("AddOnNames", typeof(string));
                            dt.Columns.Add("PackageName", typeof(string));

                            foreach (DataRow row in dt.Rows)
                            {
                                // Use single service name directly
                                string serviceName = row["ServiceName"] != DBNull.Value ?
                                    row["ServiceName"].ToString() : "";
                                row["ServiceNameDisplay"] = !string.IsNullOrEmpty(serviceName) ?
                                    serviceName : "-";

                                // Get addon names (multiple addons separated by comma)
                                string addonIds = row["AddOnIDs"] != DBNull.Value ?
                                    row["AddOnIDs"].ToString() : "";

                                int? packageId = null;
                                if (row["PackageID"] != DBNull.Value && row["PackageID"] != null)
                                {
                                    if (int.TryParse(row["PackageID"].ToString(), out int parsedPackageId))
                                    {
                                        packageId = parsedPackageId;
                                    }
                                }

                                // Get addon names using the optimized method
                                row["AddOnNames"] = !string.IsNullOrEmpty(addonIds) ?
                                    Database.GetAddonNamesOptimized(addonIds) : "-";

                                // Get package name
                                if (packageId.HasValue)
                                {
                                    row["PackageName"] = Database.GetPackageName(packageId) ?? "-";
                                }
                                else
                                {
                                    row["PackageName"] = "-";
                                }

                                // Ensure BarberName has a value
                                if (row["BarberName"] == DBNull.Value || string.IsNullOrEmpty(row["BarberName"].ToString()))
                                {
                                    row["BarberName"] = "-";
                                }

                                // Format TotalPrice as currency string for display
                                if (row["TotalPrice"] != DBNull.Value)
                                {
                                    if (decimal.TryParse(row["TotalPrice"].ToString(), out decimal priceValue))
                                    {
                                        row["TotalPrice"] = priceValue; // Keep as decimal for calculations
                                    }
                                }
                            }

                            dgvReports.DataSource = dt;
                        }
                    }
                }

                ConfigureDataGridView();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading reports: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Configure data grid view: Sets up column display properties and formatting
        private void ConfigureDataGridView()
        {
            // Apply small fonts and consistent styling to entire DataGridView
            dgvReports.Font = new Font("Segoe UI", 8);
            dgvReports.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
            dgvReports.ColumnHeadersDefaultCellStyle.BackColor = Color.DarkRed; // Dark red header
            dgvReports.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvReports.DefaultCellStyle.Font = new Font("Segoe UI", 8);
            dgvReports.DefaultCellStyle.ForeColor = Color.Black; // Black text for all cells
            dgvReports.DefaultCellStyle.BackColor = Color.White; // White background for all cells
            dgvReports.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245); // Light gray for alternating rows

            // Set selection colors
            dgvReports.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 200, 200); // Light gray selection
            dgvReports.DefaultCellStyle.SelectionForeColor = Color.Black;

            // Set black borders
            dgvReports.GridColor = Color.Black;
            dgvReports.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvReports.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgvReports.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

            // Hide ServiceID, AddOnIDs, PackageID, and ReservationID columns
            string[] columnsToHide = { "ServiceID", "ServiceName", "AddOnIDs", "PackageID", "ReservationID", "Status" };

            foreach (string columnName in columnsToHide)
            {
                if (dgvReports.Columns.Contains(columnName))
                {
                    dgvReports.Columns[columnName].Visible = false;
                }
            }

            // Define column widths for better fit (QueueNumber removed)
            var columnConfigs = new Dictionary<string, (int width, string header)>
            {
                { "CustomerName", (120, "Customer Name") },
                { "ContactNumber", (100, "Contact No.") },
                { "ServiceNameDisplay", (120, "Service") }, // Single service now
                { "AddOnNames", (150, "Add-ons") },
                { "PackageName", (90, "Package") },
                { "BarberName", (90, "Barber") },
                { "TicketNumber", (80, "Ticket No") },
                { "TotalPrice", (90, "Total Price") },
                { "CreatedAt", (120, "Created Date") }
            };

            // Configure each column
            foreach (var config in columnConfigs)
            {
                string colName = config.Key;

                if (dgvReports.Columns.Contains(colName))
                {
                    var column = dgvReports.Columns[colName];
                    column.Visible = true;
                    column.HeaderText = config.Value.header;
                    column.Width = config.Value.width;
                    column.DefaultCellStyle.Font = new Font("Segoe UI", 8);
                    column.DefaultCellStyle.ForeColor = Color.Black; // Black text for all cells
                    column.DefaultCellStyle.BackColor = Color.White; // White background
                    column.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 200, 200); // Light gray selection
                    column.DefaultCellStyle.SelectionForeColor = Color.Black;

                    // Special formatting for TotalPrice column - FIXED FORMATTING
                    if (colName == "TotalPrice")
                    {
                        column.DefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240); // Light gray for price
                        column.DefaultCellStyle.ForeColor = Color.Black;
                        column.DefaultCellStyle.Font = new Font("Segoe UI", 8, FontStyle.Bold);
                        column.DefaultCellStyle.Format = "C"; // Currency format
                        column.DefaultCellStyle.FormatProvider = CultureInfo.GetCultureInfo("en-PH"); // Philippine Peso format
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                        column.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 200, 200);
                        column.DefaultCellStyle.SelectionForeColor = Color.Black;
                    }
                    else if (colName == "CreatedAt")
                    {
                        column.DefaultCellStyle.Format = "MM/dd/yyyy hh:mm tt";
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                    }
                    else if (colName == "AddOnNames")
                    {
                        column.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.TopLeft;
                        column.DefaultCellStyle.BackColor = Color.White;
                        column.DefaultCellStyle.ForeColor = Color.Black;
                    }
                    else
                    {
                        // For all other columns - white with black text
                        column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                        column.DefaultCellStyle.BackColor = Color.White;
                        column.DefaultCellStyle.ForeColor = Color.Black;
                    }
                }
            }

            // Set column order (QueueNumber removed)
            var columnOrder = new List<string>
            {
                "CustomerName",
                "ContactNumber",
                "ServiceNameDisplay", // Single service now
                "AddOnNames",
                "PackageName",
                "BarberName",
                "TicketNumber",
                "TotalPrice",
                "CreatedAt"
            };

            int displayIndex = 0;
            foreach (string columnName in columnOrder)
            {
                if (dgvReports.Columns.Contains(columnName))
                {
                    dgvReports.Columns[columnName].DisplayIndex = displayIndex++;
                }
            }

            // Set row height to accommodate multiple services/addons
            dgvReports.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgvReports.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

            // Enable alternating row colors
            dgvReports.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245); // Light gray for alternating
            dgvReports.AlternatingRowsDefaultCellStyle.ForeColor = Color.Black;

            // Set grid appearance
            dgvReports.GridColor = Color.Black;
            dgvReports.BorderStyle = BorderStyle.FixedSingle;
            dgvReports.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvReports.RowHeadersVisible = false;

            // Set auto fill mode
            dgvReports.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Adjust column widths after auto fill
            AdjustColumnWidths();
        }

        // Helper method to adjust column widths based on content
        private void AdjustColumnWidths()
        {
            if (dgvReports.Columns.Count == 0) return;

            // Set fill weights for columns (QueueNumber removed)
            var columnWeights = new Dictionary<string, float>
            {
                { "CustomerName", 1.2f },
                { "ContactNumber", 1.0f },
                { "ServiceNameDisplay", 1.5f }, // Single service column width
                { "AddOnNames", 1.5f },
                { "PackageName", 0.8f },
                { "BarberName", 0.9f },
                { "TicketNumber", 0.7f },
                { "TotalPrice", 0.9f },
                { "CreatedAt", 1.2f }
            };

            foreach (var weight in columnWeights)
            {
                if (dgvReports.Columns.Contains(weight.Key))
                {
                    dgvReports.Columns[weight.Key].FillWeight = weight.Value;
                }
            }
        }

        // Update summary: Calculates and displays total reservations and income
        private void UpdateSummary()
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // Total reservations for date range (Only 'Done' status)
                    string totalQuery = "SELECT COUNT(*) FROM Reservations WHERE Status = 'Done' AND date(CreatedAt) BETWEEN @fromDate AND @toDate";
                    using (var cmd = new SQLiteCommand(totalQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@fromDate", dtFrom.Value.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@toDate", dtTo.Value.ToString("yyyy-MM-dd"));
                        int totalReservations = Convert.ToInt32(cmd.ExecuteScalar());

                        // Total income for date range (Only 'Done' status)
                        string incomeQuery = "SELECT COALESCE(SUM(TotalPrice), 0) FROM Reservations WHERE Status = 'Done' AND date(CreatedAt) BETWEEN @fromDate AND @toDate";
                        cmd.CommandText = incomeQuery;
                        decimal totalIncome = Convert.ToDecimal(cmd.ExecuteScalar());

                        // Update labels - FIXED CURRENCY FORMATTING
                        lblTotalReservations.Text = $"Total Reservations: {totalReservations}";
                        lblTotalIncome.Text = $"Total Income: {totalIncome.ToString("C", CultureInfo.GetCultureInfo("en-PH"))}";
                    }
                }
            }
            catch (Exception ex)
            {
                lblTotalReservations.Text = "Total Reservations: Error";
                lblTotalIncome.Text = "Total Income: Error";
                Console.WriteLine($"Error updating summary: {ex.Message}");
            }
        }

        // Date picker value changed: Validate date ranges
        private void DatePicker_ValueChanged(object sender, EventArgs e)
        {
            // Prevent fromDate from being after toDate
            if (dtFrom.Value > dtTo.Value)
            {
                if (sender == dtFrom)
                {
                    dtTo.Value = dtFrom.Value;
                }
                else if (sender == dtTo)
                {
                    dtFrom.Value = dtTo.Value;
                }
            }

            // Update the date range label
            UpdateDateRangeLabel();
        }

        // Update date range label: Shows the selected date range
        private void UpdateDateRangeLabel()
        {
            lblDateRange.Text = $"Showing: {dtFrom.Value:MMM dd, yyyy} to {dtTo.Value:MMM dd, yyyy}";
        }

        // Show charts button: Displays bar chart of chair usage for chairs 1-8
        private void btnShowCharts_Click(object sender, EventArgs e)
        {
            try
            {
                Form chartForm = new Form
                {
                    Text = $"Chair Usage Report - {dtFrom.Value:MMM dd} to {dtTo.Value:MMM dd, yyyy}",
                    Width = 900,
                    Height = 600,
                    StartPosition = FormStartPosition.CenterScreen,
                    MinimizeBox = true,
                    MaximizeBox = true,
                    FormBorderStyle = FormBorderStyle.Sizable
                };

                Chart barChart = new Chart
                {
                    Dock = DockStyle.Fill
                };

                ChartArea chartArea = new ChartArea();
                chartArea.AxisX.Title = "Chairs & Barbers";
                chartArea.AxisY.Title = "Number of Customers";
                chartArea.AxisX.Interval = 1;
                chartArea.AxisY.Interval = 1;
                barChart.ChartAreas.Add(chartArea);

                Series series = new Series
                {
                    Name = "ChairUsage",
                    ChartType = SeriesChartType.Column,
                    IsValueShownAsLabel = true,
                    LabelFormat = "#,##0",
                    Color = Color.SteelBlue
                };

                // Load chair data for chairs 1-8 (Only 'Done' reservations)
                LoadChairData(series);

                barChart.Series.Add(series);
                barChart.Titles.Add($"Customer Count per Chair (Chairs 1-8)\n{dtFrom.Value:MMM dd} to {dtTo.Value:MMM dd, yyyy}");
                barChart.Titles[0].Font = new Font("Segoe UI", 12, FontStyle.Bold);

                Legend legend = new Legend
                {
                    Docking = Docking.Bottom,
                    Alignment = StringAlignment.Center,
                    Font = new Font("Segoe UI", 8)
                };
                barChart.Legends.Add(legend);

                chartForm.Controls.Add(barChart);
                chartForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error displaying charts: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Load chair data: Populates series with chair usage statistics
        private void LoadChairData(Series series)
        {
            using (var conn = Database.GetConnection())
            {
                string query = @"
                    SELECT 
                        COALESCE(c.ChairName, 'Chair ' || c.ChairID) || ' - ' || COALESCE(c.BarberName, 'No Barber') AS ChairBarber,
                        COUNT(r.ReservationID) AS CustomerCount
                    FROM Chairs c
                    LEFT JOIN Reservations r ON c.ChairID = r.ChairID 
                        AND r.Status = 'Done'  -- Only count 'Done' reservations
                        AND date(r.CreatedAt) BETWEEN @fromDate AND @toDate
                    WHERE c.ChairID BETWEEN 1 AND 8
                    GROUP BY c.ChairID, c.ChairName, c.BarberName
                    ORDER BY c.ChairID;";

                using (var cmd = new SQLiteCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@fromDate", dtFrom.Value.ToString("yyyy-MM-dd"));
                    cmd.Parameters.AddWithValue("@toDate", dtTo.Value.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string chairBarber = reader["ChairBarber"].ToString();
                            int customerCount = Convert.ToInt32(reader["CustomerCount"]);

                            DataPoint point = new DataPoint();
                            point.SetValueXY(chairBarber, customerCount);
                            point.Label = customerCount.ToString();
                            point.LegendText = $"{chairBarber}: {customerCount}";
                            series.Points.Add(point);
                        }
                    }
                }
            }
        }

        // Show services button: Displays pie charts for services, add-ons, and packages
        private void btnShowServices_Click(object sender, EventArgs e)
        {
            try
            {
                Form chartForm = new Form
                {
                    Text = $"Services, Add-ons & Packages Report - {dtFrom.Value:MMM dd} to {dtTo.Value:MMM dd, yyyy}",
                    Width = 1000,
                    Height = 700,
                    StartPosition = FormStartPosition.CenterScreen,
                    MinimizeBox = true,
                    MaximizeBox = true,
                    FormBorderStyle = FormBorderStyle.Sizable
                };

                TableLayoutPanel tableLayout = new TableLayoutPanel
                {
                    Dock = DockStyle.Fill,
                    ColumnCount = 2,
                    RowCount = 2
                };
                tableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                tableLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
                tableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
                tableLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

                // Create charts with smaller fonts
                Chart servicesChart = CreatePieChart("Services Distribution");
                Chart addonsChart = CreatePieChart("Add-ons Distribution");
                Chart packagesChart = CreatePieChart("Packages Distribution");

                // Load data with date filter (Only 'Done' reservations)
                LoadServicesData(servicesChart.Series[0]);
                LoadAddonsData(addonsChart.Series[0]);
                LoadPackagesData(packagesChart.Series[0]);

                // Add charts to layout
                tableLayout.Controls.Add(servicesChart, 0, 0);
                tableLayout.Controls.Add(addonsChart, 1, 0);
                tableLayout.Controls.Add(packagesChart, 0, 1);
                tableLayout.SetColumnSpan(packagesChart, 2);

                chartForm.Controls.Add(tableLayout);
                chartForm.ShowDialog();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error displaying services charts: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Create pie chart: Sets up a pie chart with specified title
        private Chart CreatePieChart(string title)
        {
            Chart chart = new Chart();
            ChartArea chartArea = new ChartArea();
            chart.ChartAreas.Add(chartArea);

            Series series = new Series
            {
                Name = title,
                ChartType = SeriesChartType.Pie,
                IsValueShownAsLabel = false,
                LabelFormat = "#,##0"
            };

            chart.Series.Add(series);
            chart.Titles.Add(title);
            chart.Titles[0].Font = new Font("Segoe UI", 9, FontStyle.Bold);

            Legend legend = new Legend
            {
                Docking = Docking.Bottom,
                Alignment = StringAlignment.Center,
                Font = new Font("Segoe UI", 7)
            };
            chart.Legends.Add(legend);

            return chart;
        }

        // Load services data: Populates pie chart with service usage statistics (Only 'Done' reservations)
        private void LoadServicesData(Series series)
        {
            using (var conn = Database.GetConnection())
            {
                string query = @"
                    SELECT 
                        s.ServiceName,
                        COUNT(r.ReservationID) AS ServiceCount
                    FROM Reservations r
                    LEFT JOIN Services s ON r.ServiceID = s.ServiceID
                    WHERE r.Status = 'Done'  -- Only 'Done' reservations
                    AND date(r.CreatedAt) BETWEEN @fromDate AND @toDate
                    GROUP BY s.ServiceName
                    HAVING s.ServiceName IS NOT NULL AND s.ServiceName != ''
                    ORDER BY ServiceCount DESC;";

                LoadPieChartData(series, query);
            }
        }

        // Load addons data: Populates pie chart with add-on usage statistics (Only 'Done' reservations)
        private void LoadAddonsData(Series series)
        {
            using (var conn = Database.GetConnection())
            {
                string query = @"
                    SELECT 
                        a.AddOnName,
                        COUNT(DISTINCT r.ReservationID) as AddOnCount
                    FROM AddOns a
                    LEFT JOIN Reservations r ON 
                        r.Status = 'Done' 
                        AND date(r.CreatedAt) BETWEEN @fromDate AND @toDate
                        AND (
                            r.AddOnIDs = CAST(a.AddOnID AS TEXT) 
                            OR r.AddOnIDs LIKE a.AddOnID || ',%' 
                            OR r.AddOnIDs LIKE '%,' || a.AddOnID || ',%'
                            OR r.AddOnIDs LIKE '%,' || a.AddOnID
                        )
                    WHERE a.AddOnName IS NOT NULL AND a.AddOnName != ''
                    GROUP BY a.AddOnName
                    HAVING COUNT(DISTINCT r.ReservationID) > 0
                    ORDER BY AddOnCount DESC;";

                LoadPieChartData(series, query);
            }
        }

        // Load packages data: Populates pie chart with package usage statistics (Only 'Done' reservations)
        private void LoadPackagesData(Series series)
        {
            using (var conn = Database.GetConnection())
            {
                string query = @"
                    SELECT 
                        p.PackageName,
                        COUNT(r.ReservationID) AS PackageCount
                    FROM Reservations r
                    LEFT JOIN Packages p ON r.PackageID = p.PackageID
                    WHERE r.Status = 'Done'  -- Only 'Done' reservations
                    AND date(r.CreatedAt) BETWEEN @fromDate AND @toDate
                    GROUP BY p.PackageName
                    HAVING p.PackageName IS NOT NULL AND p.PackageName != ''
                    ORDER BY PackageCount DESC;";

                LoadPieChartData(series, query);
            }
        }

        // Load pie chart data: Generic method to populate pie chart series from SQL query
        private void LoadPieChartData(Series series, string query)
        {
            using (var conn = Database.GetConnection())
            using (var cmd = new SQLiteCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@fromDate", dtFrom.Value.ToString("yyyy-MM-dd"));
                cmd.Parameters.AddWithValue("@toDate", dtTo.Value.ToString("yyyy-MM-dd"));

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string name = reader[0].ToString();
                        int count = Convert.ToInt32(reader[1]);

                        DataPoint point = new DataPoint();
                        point.SetValueY(count);
                        point.LegendText = $"{name}: {count}";
                        series.Points.Add(point);
                    }
                }
            }
        }

        // Filter button: Applies date filters and reloads reports
        private void btnFilter_Click(object sender, EventArgs e)
        {
            // Validate date range
            if (dtFrom.Value > dtTo.Value)
            {
                MessageBox.Show("'From' date cannot be after 'To' date.",
                              "Invalid Date Range",
                              MessageBoxButtons.OK,
                              MessageBoxIcon.Warning);
                dtTo.Value = dtFrom.Value;
                return;
            }

            LoadReports();
            UpdateSummary();
            UpdateDateRangeLabel();
        }

        // Show all button: Resets filters and displays all reports
        private void btnShowAll_Click(object sender, EventArgs e)
        {
            try
            {
                using (var conn = Database.GetConnection())
                {
                    // Get earliest date (Only 'Done' reservations)
                    string minDateQuery = "SELECT MIN(date(CreatedAt)) FROM Reservations WHERE Status = 'Done'";
                    object minDateObj = new SQLiteCommand(minDateQuery, conn).ExecuteScalar();

                    // Get latest date (Only 'Done' reservations)
                    string maxDateQuery = "SELECT MAX(date(CreatedAt)) FROM Reservations WHERE Status = 'Done'";
                    object maxDateObj = new SQLiteCommand(maxDateQuery, conn).ExecuteScalar();

                    if (minDateObj != DBNull.Value && maxDateObj != DBNull.Value)
                    {
                        DateTime minDate = DateTime.Parse(minDateObj.ToString());
                        DateTime maxDate = DateTime.Parse(maxDateObj.ToString());

                        dtFrom.Value = minDate;
                        dtTo.Value = maxDate;
                    }
                    else
                    {
                        // If no data, use default range
                        dtFrom.Value = DateTime.Now.AddMonths(-1);
                        dtTo.Value = DateTime.Now;
                    }
                }

                LoadReports();
                UpdateSummary();
                UpdateDateRangeLabel();
                MessageBox.Show("Showing all available data.", "Show All", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading all data: {ex.Message}", "Error",
                              MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Generate CSV content: Converts DataTable to CSV format string with proper date handling
        private string GenerateCsvContent(DataTable dataTable)
        {
            StringBuilder csvContent = new StringBuilder();

            // Add UTF-8 BOM for Excel compatibility
            csvContent.Append('\uFEFF');

            // Add headers with date range info
            csvContent.AppendLine("Jelo's Barbershop Report");
            csvContent.AppendLine($"Date Range: {dtFrom.Value:MMM dd, yyyy} to {dtTo.Value:MMM dd, yyyy}");
            csvContent.AppendLine($"Generated on: {DateTime.Now:MMM dd, yyyy hh:mm tt}");
            csvContent.AppendLine();

            // Add headers in the order they appear in the DataGridView
            var headers = new List<string>();
            for (int i = 0; i < dgvReports.Columns.Count; i++)
            {
                var column = dgvReports.Columns[i];
                if (column.Visible)
                {
                    headers.Add(EscapeCsvValue(column.HeaderText));
                }
            }
            csvContent.AppendLine(string.Join(",", headers));

            // Add data rows with proper formatting
            foreach (DataRow row in dataTable.Rows)
            {
                var rowValues = new List<string>();
                for (int i = 0; i < dgvReports.Columns.Count; i++)
                {
                    var column = dgvReports.Columns[i];
                    if (column.Visible)
                    {
                        string value = "";
                        if (row.Table.Columns.Contains(column.DataPropertyName))
                        {
                            object cellValue = row[column.DataPropertyName];

                            if (cellValue != DBNull.Value && cellValue != null)
                            {
                                // Handle different data types
                                if (column.DataPropertyName == "CreatedAt")
                                {
                                    if (DateTime.TryParse(cellValue.ToString(), out DateTime dateValue))
                                    {
                                        value = dateValue.ToString("MM/dd/yyyy hh:mm tt");
                                    }
                                    else
                                    {
                                        value = cellValue.ToString();
                                    }
                                }
                                else if (column.DataPropertyName == "TotalPrice")
                                {
                                    if (decimal.TryParse(cellValue.ToString(), out decimal priceValue))
                                    {
                                        // Format as currency for Excel - Excel will recognize this as a number
                                        value = priceValue.ToString("0.00", CultureInfo.InvariantCulture);
                                    }
                                    else
                                    {
                                        value = cellValue.ToString();
                                    }
                                }
                                else
                                {
                                    value = cellValue.ToString();
                                }
                            }
                        }
                        rowValues.Add(EscapeCsvValue(value));
                    }
                }
                csvContent.AppendLine(string.Join(",", rowValues));
            }

            // Add summary (Updated column count to 9 since QueueNumber removed)
            csvContent.AppendLine();
            csvContent.AppendLine();

            int totalReservations = dataTable.Rows.Count;
            decimal totalIncome = 0;
            foreach (DataRow row in dataTable.Rows)
            {
                if (row["TotalPrice"] != DBNull.Value)
                {
                    decimal price;
                    if (decimal.TryParse(row["TotalPrice"].ToString(), out price))
                    {
                        totalIncome += price;
                    }
                }
            }

            csvContent.AppendLine($"Total Reservations,{totalReservations}");
            csvContent.AppendLine($"Total Income,{totalIncome.ToString("0.00", CultureInfo.InvariantCulture)}");

            return csvContent.ToString();
        }

        // Generate HTML content with colored headers
        private string GenerateHtmlContent(DataTable dataTable)
        {
            StringBuilder html = new StringBuilder();

            // HTML header with styling
            html.AppendLine("<!DOCTYPE html>");
            html.AppendLine("<html>");
            html.AppendLine("<head>");
            html.AppendLine("<meta charset='UTF-8'>");
            html.AppendLine("<style>");
            html.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
            html.AppendLine("h2, h3, h4 { color: #333; }");
            html.AppendLine("table { border-collapse: collapse; width: 100%; margin-top: 20px; font-size: 12px; }");
            html.AppendLine("th { background-color: #8B0000; color: white; padding: 10px; text-align: left; font-weight: bold; border: 1px solid #ddd; }");
            html.AppendLine("td { padding: 8px; border: 1px solid #ddd; }");
            html.AppendLine("tr:nth-child(even) { background-color: #f9f9f9; }");
            html.AppendLine("tr:hover { background-color: #f5f5f5; }");
            html.AppendLine(".total-price { text-align: right; font-weight: bold; }");
            html.AppendLine(".summary { margin-top: 20px; padding: 15px; background-color: #f0f0f0; border-left: 5px solid #8B0000; }");
            html.AppendLine(".summary h3 { margin-top: 0; color: #8B0000; }");
            html.AppendLine("</style>");
            html.AppendLine("<title>Jelo's Barbershop Report</title>");
            html.AppendLine("</head>");
            html.AppendLine("<body>");

            // Title
            html.AppendLine("<h2>Jelo's Barbershop Report</h2>");
            html.AppendLine("<h3>Date Range: " + dtFrom.Value.ToString("MMMM dd, yyyy") + " to " + dtTo.Value.ToString("MMMM dd, yyyy") + "</h3>");
            html.AppendLine("<h4>Generated on: " + DateTime.Now.ToString("MMMM dd, yyyy hh:mm tt") + "</h4>");

            // Table
            html.AppendLine("<table>");

            // Table headers
            html.AppendLine("<tr>");
            for (int i = 0; i < dgvReports.Columns.Count; i++)
            {
                var column = dgvReports.Columns[i];
                if (column.Visible)
                {
                    html.AppendLine("<th>" + EscapeHtml(column.HeaderText) + "</th>");
                }
            }
            html.AppendLine("</tr>");

            // Table data with proper date handling
            foreach (DataRow row in dataTable.Rows)
            {
                html.AppendLine("<tr>");
                for (int i = 0; i < dgvReports.Columns.Count; i++)
                {
                    var column = dgvReports.Columns[i];
                    if (column.Visible)
                    {
                        string value = "";
                        if (row.Table.Columns.Contains(column.DataPropertyName))
                        {
                            object cellValue = row[column.DataPropertyName];

                            if (cellValue != DBNull.Value && cellValue != null)
                            {
                                if (column.DataPropertyName == "CreatedAt")
                                {
                                    if (DateTime.TryParse(cellValue.ToString(), out DateTime dateValue))
                                    {
                                        value = dateValue.ToString("MM/dd/yyyy hh:mm tt");
                                    }
                                    else
                                    {
                                        value = cellValue.ToString();
                                    }
                                }
                                else if (column.DataPropertyName == "TotalPrice")
                                {
                                    if (decimal.TryParse(cellValue.ToString(), out decimal priceValue))
                                    {
                                        value = priceValue.ToString("C", CultureInfo.GetCultureInfo("en-PH"));
                                        html.AppendLine("<td class='total-price'>" + EscapeHtml(value) + "</td>");
                                        continue;
                                    }
                                    else
                                    {
                                        value = cellValue.ToString();
                                    }
                                }
                                else
                                {
                                    value = cellValue.ToString();
                                }
                            }
                        }

                        if (column.DataPropertyName == "TotalPrice")
                        {
                            html.AppendLine("<td class='total-price'>" + EscapeHtml(value) + "</td>");
                        }
                        else
                        {
                            html.AppendLine("<td>" + EscapeHtml(value) + "</td>");
                        }
                    }
                }
                html.AppendLine("</tr>");
            }
            html.AppendLine("</table>");

            // Summary
            int totalReservations = dataTable.Rows.Count;
            decimal totalIncome = 0;
            foreach (DataRow row in dataTable.Rows)
            {
                if (row["TotalPrice"] != DBNull.Value)
                {
                    decimal price;
                    if (decimal.TryParse(row["TotalPrice"].ToString(), out price))
                    {
                        totalIncome += price;
                    }
                }
            }

            html.AppendLine("<div class='summary'>");
            html.AppendLine("<h3>Summary</h3>");
            html.AppendLine("<p><strong>Total Reservations:</strong> " + totalReservations.ToString() + "</p>");
            html.AppendLine("<p><strong>Total Income:</strong> " + totalIncome.ToString("C", CultureInfo.GetCultureInfo("en-PH")) + "</p>");
            html.AppendLine("</div>");

            html.AppendLine("</body>");
            html.AppendLine("</html>");

            return html.ToString();
        }

        // Escape CSV value: Formats values properly for CSV
        private string EscapeCsvValue(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "\"\"";

            if (value.Contains(",") || value.Contains("\"") || value.Contains("\n") || value.Contains("\r"))
            {
                value = value.Replace("\"", "\"\"");
                return $"\"{value}\"";
            }

            return value;
        }

        // Escape HTML value
        private string EscapeHtml(string input)
        {
            if (string.IsNullOrEmpty(input)) return "";
            // Use System.Web if available, otherwise use simple replacement
            try
            {
                return System.Web.HttpUtility.HtmlEncode(input);
            }
            catch
            {
                // Fallback if System.Web is not available
                return input.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#39;");
            }
        }

        // Clear selection
        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvReports.ClearSelection();
            if (dgvReports.Rows.Count > 0)
                dgvReports.FirstDisplayedScrollingRowIndex = 0;
        }
    }
}