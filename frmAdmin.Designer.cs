namespace JelosBarbershopSystem
{
    partial class frmAdmin
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private
            void InitializeComponent()
        {
            this.pnlSidebar = new System.Windows.Forms.Panel();
            this.btnSettings = new System.Windows.Forms.Button();
            this.btnShowKiosk = new System.Windows.Forms.Button();
            this.btnShowQueue = new System.Windows.Forms.Button();
            this.btnLogout = new System.Windows.Forms.Button();
            this.btnReports = new System.Windows.Forms.Button();
            this.btnReservations = new System.Windows.Forms.Button();
            this.btnChairs = new System.Windows.Forms.Button();
            this.btnBarbers = new System.Windows.Forms.Button();
            this.btnPackages = new System.Windows.Forms.Button();
            this.btnAddons = new System.Windows.Forms.Button();
            this.btnServices = new System.Windows.Forms.Button();
            this.pnlMain = new System.Windows.Forms.Panel();
            this.BtnPrinterConfig = new System.Windows.Forms.Button();
            this.btnTickets = new System.Windows.Forms.Button();
            this.pnlSidebar.SuspendLayout();
            this.SuspendLayout();
            // 
            // pnlSidebar
            // 
            this.pnlSidebar.BackColor = System.Drawing.Color.DarkRed;
            this.pnlSidebar.Controls.Add(this.btnTickets);
            this.pnlSidebar.Controls.Add(this.BtnPrinterConfig);
            this.pnlSidebar.Controls.Add(this.btnSettings);
            this.pnlSidebar.Controls.Add(this.btnShowKiosk);
            this.pnlSidebar.Controls.Add(this.btnShowQueue);
            this.pnlSidebar.Controls.Add(this.btnLogout);
            this.pnlSidebar.Controls.Add(this.btnReports);
            this.pnlSidebar.Controls.Add(this.btnReservations);
            this.pnlSidebar.Controls.Add(this.btnChairs);
            this.pnlSidebar.Controls.Add(this.btnBarbers);
            this.pnlSidebar.Controls.Add(this.btnPackages);
            this.pnlSidebar.Controls.Add(this.btnAddons);
            this.pnlSidebar.Controls.Add(this.btnServices);
            this.pnlSidebar.Dock = System.Windows.Forms.DockStyle.Left;
            this.pnlSidebar.Location = new System.Drawing.Point(0, 0);
            this.pnlSidebar.Name = "pnlSidebar";
            this.pnlSidebar.Size = new System.Drawing.Size(200, 601);
            this.pnlSidebar.TabIndex = 0;
            // 
            // btnSettings
            // 
            this.btnSettings.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnSettings.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnSettings.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnSettings.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSettings.ForeColor = System.Drawing.Color.White;
            this.btnSettings.Location = new System.Drawing.Point(0, 405);
            this.btnSettings.Name = "btnSettings";
            this.btnSettings.Size = new System.Drawing.Size(200, 45);
            this.btnSettings.TabIndex = 13;
            this.btnSettings.Text = "Buttons";
            this.btnSettings.UseVisualStyleBackColor = true;
            this.btnSettings.Click += new System.EventHandler(this.btnSettings_Click);
            // 
            // btnShowKiosk
            // 
            this.btnShowKiosk.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnShowKiosk.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnShowKiosk.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnShowKiosk.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnShowKiosk.ForeColor = System.Drawing.Color.White;
            this.btnShowKiosk.Location = new System.Drawing.Point(0, 360);
            this.btnShowKiosk.Name = "btnShowKiosk";
            this.btnShowKiosk.Size = new System.Drawing.Size(200, 45);
            this.btnShowKiosk.TabIndex = 11;
            this.btnShowKiosk.Text = "Show Kiosk";
            this.btnShowKiosk.UseVisualStyleBackColor = true;
            this.btnShowKiosk.Click += new System.EventHandler(this.btnShowKiosk_Click);
            // 
            // btnShowQueue
            // 
            this.btnShowQueue.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnShowQueue.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnShowQueue.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnShowQueue.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnShowQueue.ForeColor = System.Drawing.Color.White;
            this.btnShowQueue.Location = new System.Drawing.Point(0, 315);
            this.btnShowQueue.Name = "btnShowQueue";
            this.btnShowQueue.Size = new System.Drawing.Size(200, 45);
            this.btnShowQueue.TabIndex = 10;
            this.btnShowQueue.Text = "Show Queue";
            this.btnShowQueue.UseVisualStyleBackColor = true;
            this.btnShowQueue.Click += new System.EventHandler(this.btnShowQueue_Click);
            // 
            // btnLogout
            // 
            this.btnLogout.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnLogout.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.btnLogout.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnLogout.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnLogout.ForeColor = System.Drawing.Color.White;
            this.btnLogout.Location = new System.Drawing.Point(0, 556);
            this.btnLogout.Name = "btnLogout";
            this.btnLogout.Size = new System.Drawing.Size(200, 45);
            this.btnLogout.TabIndex = 9;
            this.btnLogout.Text = "Logout";
            this.btnLogout.UseVisualStyleBackColor = true;
            this.btnLogout.Click += new System.EventHandler(this.btnLogout_Click);
            // 
            // btnReports
            // 
            this.btnReports.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReports.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnReports.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReports.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnReports.ForeColor = System.Drawing.Color.White;
            this.btnReports.Location = new System.Drawing.Point(0, 270);
            this.btnReports.Name = "btnReports";
            this.btnReports.Size = new System.Drawing.Size(200, 45);
            this.btnReports.TabIndex = 8;
            this.btnReports.Text = "Reports";
            this.btnReports.UseVisualStyleBackColor = true;
            this.btnReports.Click += new System.EventHandler(this.btnReports_Click);
            // 
            // btnReservations
            // 
            this.btnReservations.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnReservations.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnReservations.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnReservations.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnReservations.ForeColor = System.Drawing.Color.White;
            this.btnReservations.Location = new System.Drawing.Point(0, 225);
            this.btnReservations.Name = "btnReservations";
            this.btnReservations.Size = new System.Drawing.Size(200, 45);
            this.btnReservations.TabIndex = 6;
            this.btnReservations.Text = "Reservations";
            this.btnReservations.UseVisualStyleBackColor = true;
            this.btnReservations.Click += new System.EventHandler(this.btnReservations_Click);
            // 
            // btnChairs
            // 
            this.btnChairs.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnChairs.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnChairs.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnChairs.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnChairs.ForeColor = System.Drawing.Color.White;
            this.btnChairs.Location = new System.Drawing.Point(0, 180);
            this.btnChairs.Name = "btnChairs";
            this.btnChairs.Size = new System.Drawing.Size(200, 45);
            this.btnChairs.TabIndex = 5;
            this.btnChairs.Text = "Chair Assignment";
            this.btnChairs.UseVisualStyleBackColor = true;
            this.btnChairs.Click += new System.EventHandler(this.btnChairs_Click);
            // 
            // btnBarbers
            // 
            this.btnBarbers.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnBarbers.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnBarbers.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnBarbers.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnBarbers.ForeColor = System.Drawing.Color.White;
            this.btnBarbers.Location = new System.Drawing.Point(0, 135);
            this.btnBarbers.Name = "btnBarbers";
            this.btnBarbers.Size = new System.Drawing.Size(200, 45);
            this.btnBarbers.TabIndex = 4;
            this.btnBarbers.Text = "Barbers";
            this.btnBarbers.UseVisualStyleBackColor = true;
            this.btnBarbers.Click += new System.EventHandler(this.btnBarbers_Click);
            // 
            // btnPackages
            // 
            this.btnPackages.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnPackages.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnPackages.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnPackages.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnPackages.ForeColor = System.Drawing.Color.White;
            this.btnPackages.Location = new System.Drawing.Point(0, 90);
            this.btnPackages.Name = "btnPackages";
            this.btnPackages.Size = new System.Drawing.Size(200, 45);
            this.btnPackages.TabIndex = 2;
            this.btnPackages.Text = "Packages";
            this.btnPackages.UseVisualStyleBackColor = true;
            this.btnPackages.Click += new System.EventHandler(this.btnPackages_Click);
            // 
            // btnAddons
            // 
            this.btnAddons.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnAddons.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnAddons.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnAddons.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnAddons.ForeColor = System.Drawing.Color.White;
            this.btnAddons.Location = new System.Drawing.Point(0, 45);
            this.btnAddons.Name = "btnAddons";
            this.btnAddons.Size = new System.Drawing.Size(200, 45);
            this.btnAddons.TabIndex = 3;
            this.btnAddons.Text = "Add-Ons";
            this.btnAddons.UseVisualStyleBackColor = true;
            this.btnAddons.Click += new System.EventHandler(this.btnAddons_Click);
            // 
            // btnServices
            // 
            this.btnServices.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnServices.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnServices.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnServices.Font = new System.Drawing.Font("Microsoft Sans Serif", 9.75F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnServices.ForeColor = System.Drawing.Color.White;
            this.btnServices.Location = new System.Drawing.Point(0, 0);
            this.btnServices.Name = "btnServices";
            this.btnServices.Size = new System.Drawing.Size(200, 45);
            this.btnServices.TabIndex = 1;
            this.btnServices.Text = "Services";
            this.btnServices.UseVisualStyleBackColor = true;
            this.btnServices.Click += new System.EventHandler(this.btnServices_Click);
            // 
            // pnlMain
            // 
            this.pnlMain.BackColor = System.Drawing.Color.WhiteSmoke;
            this.pnlMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlMain.Location = new System.Drawing.Point(200, 0);
            this.pnlMain.Name = "pnlMain";
            this.pnlMain.Size = new System.Drawing.Size(828, 601);
            this.pnlMain.TabIndex = 1;
            // 
            // BtnPrinterConfig
            // 
            this.BtnPrinterConfig.Cursor = System.Windows.Forms.Cursors.Hand;
            this.BtnPrinterConfig.Dock = System.Windows.Forms.DockStyle.Top;
            this.BtnPrinterConfig.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.BtnPrinterConfig.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.BtnPrinterConfig.ForeColor = System.Drawing.Color.White;
            this.BtnPrinterConfig.Location = new System.Drawing.Point(0, 450);
            this.BtnPrinterConfig.Name = "BtnPrinterConfig";
            this.BtnPrinterConfig.Size = new System.Drawing.Size(200, 45);
            this.BtnPrinterConfig.TabIndex = 14;
            this.BtnPrinterConfig.Text = "Printer";
            this.BtnPrinterConfig.UseVisualStyleBackColor = true;
            this.BtnPrinterConfig.Click += new System.EventHandler(this.BtnPrinterConfig_Click);
            // 
            // btnTickets
            // 
            this.btnTickets.Cursor = System.Windows.Forms.Cursors.Hand;
            this.btnTickets.Dock = System.Windows.Forms.DockStyle.Top;
            this.btnTickets.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnTickets.Font = new System.Drawing.Font("Microsoft Sans Serif", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnTickets.ForeColor = System.Drawing.Color.White;
            this.btnTickets.Location = new System.Drawing.Point(0, 495);
            this.btnTickets.Name = "btnTickets";
            this.btnTickets.Size = new System.Drawing.Size(200, 45);
            this.btnTickets.TabIndex = 15;
            this.btnTickets.Text = "Tickets";
            this.btnTickets.UseVisualStyleBackColor = true;
            this.btnTickets.Click += new System.EventHandler(this.btnTickets_Click);
            // 
            // frmAdmin
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.ClientSize = new System.Drawing.Size(1028, 601);
            this.Controls.Add(this.pnlMain);
            this.Controls.Add(this.pnlSidebar);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "frmAdmin";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Jelo\'s Barbershop - Admin Panel";
            this.WindowState = System.Windows.Forms.FormWindowState.Maximized;
            this.Load += new System.EventHandler(this.frmAdmin_Load);
            this.pnlSidebar.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.Panel pnlSidebar;
        private System.Windows.Forms.Button btnLogout;
        private System.Windows.Forms.Button btnReports;
        private System.Windows.Forms.Button btnReservations;
        private System.Windows.Forms.Button btnChairs;
        private System.Windows.Forms.Button btnBarbers;
        private System.Windows.Forms.Button btnAddons;
        private System.Windows.Forms.Button btnPackages;
        public System.Windows.Forms.Button btnServices;
        private System.Windows.Forms.Panel pnlMain;
        private System.Windows.Forms.Button btnShowKiosk;
        private System.Windows.Forms.Button btnShowQueue;
        private System.Windows.Forms.Button btnSettings;
        private System.Windows.Forms.Button BtnPrinterConfig;
        private System.Windows.Forms.Button btnTickets;
    }
}