namespace ContainerMeasurementSystem
{
    partial class FormStart
    {
        private System.ComponentModel.IContainer components = null;

        /// <summary>释放窗体设计器创建的托管组件。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>创建现代工业视觉主界面的控件树和事件连接。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.windowBar = new System.Windows.Forms.Panel();
            this.headerBottomBorder = new System.Windows.Forms.Panel();
            this.btn_close = new ContainerMeasurementSystem.ModernButton();
            this.btn_help = new ContainerMeasurementSystem.ModernButton();
            this.btn_setting = new ContainerMeasurementSystem.ModernButton();
            this.btn_lang = new ContainerMeasurementSystem.ModernButton();
            this.lblClockDate = new System.Windows.Forms.Label();
            this.lblClockTime = new System.Windows.Forms.Label();
            this.versionCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblVersion = new System.Windows.Forms.Label();
            this.lblAppTitle = new System.Windows.Forms.Label();
            this.headerDivider = new System.Windows.Forms.Panel();
            this.pictLogo = new System.Windows.Forms.PictureBox();
            this.visionCard = new ContainerMeasurementSystem.RoundedCard();
            this.viewportTopBar = new System.Windows.Forms.Panel();
            this.btnDepth = new ContainerMeasurementSystem.ModernButton();
            this.btnRgb = new ContainerMeasurementSystem.ModernButton();
            this.lblViewMode = new System.Windows.Forms.Label();
            this.pictOnline = new System.Windows.Forms.PictureBox();
            this.controlDock = new ContainerMeasurementSystem.RoundedCard();
            this.alertMessage = new ContainerMeasurementSystem.ModernStatusBanner();
            this.btnGetVolume = new ContainerMeasurementSystem.ModernButton();
            this.btnCal = new ContainerMeasurementSystem.ModernButton();
            this.btnCheckBack = new ContainerMeasurementSystem.ModernButton();
            this.btnCheckSafe = new ContainerMeasurementSystem.ModernButton();
            this.captureCard = new ContainerMeasurementSystem.RoundedCard();
            this.btnStop = new ContainerMeasurementSystem.ModernButton();
            this.btnStart = new ContainerMeasurementSystem.ModernButton();
            this.measurementCard = new ContainerMeasurementSystem.RoundedCard();
            this.latencyCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblTimeout = new System.Windows.Forms.Label();
            this.lblLatencyTitle = new System.Windows.Forms.Label();
            this.sizeCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblSize = new System.Windows.Forms.Label();
            this.lblSizeTitle = new System.Windows.Forms.Label();
            this.volumeBar = new ContainerMeasurementSystem.ModernProgressBar();
            this.lblAmount = new System.Windows.Forms.Label();
            this.lblVolumeTitle = new System.Windows.Forms.Label();
            this.warnCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblWarn = new System.Windows.Forms.Label();
            this.lblResultTitle = new System.Windows.Forms.Label();
            this.deviceCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblServerInfo = new System.Windows.Forms.Label();
            this.lblServerTitle = new System.Windows.Forms.Label();
            this.lblDeviceNo = new System.Windows.Forms.Label();
            this.lblStationTitle = new System.Windows.Forms.Label();
            this.lblSoftWare = new System.Windows.Forms.Label();
            this.lblSdkTitle = new System.Windows.Forms.Label();
            this.lblSerialNo = new System.Windows.Forms.Label();
            this.lblSerialTitle = new System.Windows.Forms.Label();
            this.lblDeviceTitle = new System.Windows.Forms.Label();
            this.notifyIcon = new System.Windows.Forms.NotifyIcon(this.components);
            this.clockTimer = new System.Windows.Forms.Timer(this.components);
            this.windowBar.SuspendLayout();
            this.versionCard.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictLogo)).BeginInit();
            this.visionCard.SuspendLayout();
            this.viewportTopBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictOnline)).BeginInit();
            this.controlDock.SuspendLayout();
            this.captureCard.SuspendLayout();
            this.measurementCard.SuspendLayout();
            this.latencyCard.SuspendLayout();
            this.sizeCard.SuspendLayout();
            this.warnCard.SuspendLayout();
            this.deviceCard.SuspendLayout();
            this.SuspendLayout();
            //
            // windowBar
            //
            this.windowBar.BackColor = System.Drawing.Color.White;
            this.windowBar.Controls.Add(this.headerBottomBorder);
            this.windowBar.Controls.Add(this.btn_close);
            this.windowBar.Controls.Add(this.btn_help);
            this.windowBar.Controls.Add(this.btn_setting);
            this.windowBar.Controls.Add(this.btn_lang);
            this.windowBar.Controls.Add(this.lblClockDate);
            this.windowBar.Controls.Add(this.lblClockTime);
            this.windowBar.Controls.Add(this.versionCard);
            this.windowBar.Controls.Add(this.lblAppTitle);
            this.windowBar.Controls.Add(this.headerDivider);
            this.windowBar.Controls.Add(this.pictLogo);
            this.windowBar.Location = new System.Drawing.Point(1, 1);
            this.windowBar.Name = "windowBar";
            this.windowBar.Size = new System.Drawing.Size(1098, 58);
            this.windowBar.TabIndex = 0;
            this.windowBar.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Header_MouseDown);
            this.windowBar.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Header_MouseMove);
            this.windowBar.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Header_MouseUp);
            //
            // headerBottomBorder
            //
            this.headerBottomBorder.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.headerBottomBorder.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.headerBottomBorder.Location = new System.Drawing.Point(0, 57);
            this.headerBottomBorder.Name = "headerBottomBorder";
            this.headerBottomBorder.Size = new System.Drawing.Size(1098, 1);
            this.headerBottomBorder.TabIndex = 10;
            //
            // btn_close
            //
            this.btn_close.BorderColor = System.Drawing.Color.Transparent;
            this.btn_close.CornerRadius = 8;
            this.btn_close.FillColor = System.Drawing.Color.White;
            this.btn_close.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_close.HoverColor = System.Drawing.Color.FromArgb(254, 226, 226);
            this.btn_close.HoverTextColor = System.Drawing.Color.FromArgb(220, 38, 38);
            this.btn_close.Location = new System.Drawing.Point(1042, 11);
            this.btn_close.Name = "btn_close";
            this.btn_close.Size = new System.Drawing.Size(40, 36);
            this.btn_close.TabIndex = 4;
            this.btn_close.TabStop = false;
            this.btn_close.Text = "×";
            this.btn_close.TextColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.btn_close.UseVisualStyleBackColor = false;
            this.btn_close.Visible = false;
            this.btn_close.Click += new System.EventHandler(this.btn_close_Click);
            //
            // btn_help
            //
            this.btn_help.BorderColor = System.Drawing.Color.Transparent;
            this.btn_help.CornerRadius = 8;
            this.btn_help.FillColor = System.Drawing.Color.White;
            this.btn_help.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_help.HoverColor = System.Drawing.Color.FromArgb(241, 245, 249);
            this.btn_help.HoverTextColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.btn_help.Location = new System.Drawing.Point(1042, 11);
            this.btn_help.Name = "btn_help";
            this.btn_help.Size = new System.Drawing.Size(40, 36);
            this.btn_help.TabIndex = 3;
            this.btn_help.Text = "—";
            this.btn_help.TextColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.btn_help.UseVisualStyleBackColor = false;
            this.btn_help.Click += new System.EventHandler(this.btn_help_Click);
            //
            // btn_setting
            //
            this.btn_setting.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btn_setting.CornerRadius = 8;
            this.btn_setting.FillColor = System.Drawing.Color.White;
            this.btn_setting.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btn_setting.HoverColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.btn_setting.HoverTextColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.btn_setting.Location = new System.Drawing.Point(944, 11);
            this.btn_setting.Name = "btn_setting";
            this.btn_setting.Size = new System.Drawing.Size(90, 36);
            this.btn_setting.TabIndex = 2;
            this.btn_setting.Text = "设置";
            this.btn_setting.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btn_setting.UseVisualStyleBackColor = false;
            this.btn_setting.Click += new System.EventHandler(this.btn_setting_Click);
            //
            // btn_lang
            //
            this.btn_lang.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btn_lang.CornerRadius = 18;
            this.btn_lang.FillColor = System.Drawing.Color.White;
            this.btn_lang.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_lang.HoverColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.btn_lang.HoverTextColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btn_lang.Location = new System.Drawing.Point(882, 11);
            this.btn_lang.Name = "btn_lang";
            this.btn_lang.Size = new System.Drawing.Size(54, 36);
            this.btn_lang.TabIndex = 1;
            this.btn_lang.Text = "EN";
            this.btn_lang.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btn_lang.UseVisualStyleBackColor = false;
            this.btn_lang.Click += new System.EventHandler(this.btn_lang_Click);
            //
            // lblClockDate
            //
            this.lblClockDate.BackColor = System.Drawing.Color.Transparent;
            this.lblClockDate.Font = new System.Drawing.Font("Segoe UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblClockDate.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblClockDate.Location = new System.Drawing.Point(507, 32);
            this.lblClockDate.Name = "lblClockDate";
            this.lblClockDate.Size = new System.Drawing.Size(130, 17);
            this.lblClockDate.TabIndex = 7;
            this.lblClockDate.Text = "2026-12-09";
            this.lblClockDate.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblClockTime
            //
            this.lblClockTime.BackColor = System.Drawing.Color.Transparent;
            this.lblClockTime.Font = new System.Drawing.Font("Segoe UI", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblClockTime.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblClockTime.Location = new System.Drawing.Point(507, 7);
            this.lblClockTime.Name = "lblClockTime";
            this.lblClockTime.Size = new System.Drawing.Size(130, 26);
            this.lblClockTime.TabIndex = 6;
            this.lblClockTime.Text = "00:00:00";
            this.lblClockTime.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // versionCard
            //
            this.versionCard.BorderColor = System.Drawing.Color.FromArgb(191, 219, 254);
            this.versionCard.Controls.Add(this.lblVersion);
            this.versionCard.CornerRadius = 10;
            this.versionCard.FillColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.versionCard.Location = new System.Drawing.Point(417, 19);
            this.versionCard.Name = "versionCard";
            this.versionCard.Size = new System.Drawing.Size(48, 20);
            this.versionCard.TabIndex = 5;
            //
            // lblVersion
            //
            this.lblVersion.BackColor = System.Drawing.Color.Transparent;
            this.lblVersion.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblVersion.Font = new System.Drawing.Font("Segoe UI", 8F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVersion.ForeColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.lblVersion.Location = new System.Drawing.Point(0, 0);
            this.lblVersion.Name = "lblVersion";
            this.lblVersion.Size = new System.Drawing.Size(48, 20);
            this.lblVersion.TabIndex = 0;
            this.lblVersion.Text = "v2.0";
            this.lblVersion.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblAppTitle
            //
            this.lblAppTitle.AutoEllipsis = true;
            this.lblAppTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblAppTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblAppTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblAppTitle.Location = new System.Drawing.Point(178, 11);
            this.lblAppTitle.Name = "lblAppTitle";
            this.lblAppTitle.Size = new System.Drawing.Size(232, 36);
            this.lblAppTitle.TabIndex = 4;
            this.lblAppTitle.Text = "容积超高视觉检测";
            this.lblAppTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lblAppTitle.UseMnemonic = false;
            //
            // headerDivider
            //
            this.headerDivider.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.headerDivider.Location = new System.Drawing.Point(164, 15);
            this.headerDivider.Name = "headerDivider";
            this.headerDivider.Size = new System.Drawing.Size(1, 28);
            this.headerDivider.TabIndex = 3;
            //
            // pictLogo
            //
            this.pictLogo.BackColor = System.Drawing.Color.Transparent;
            this.pictLogo.Image = global::ContainerMeasurementSystem.Properties.Resources.logo_dws2;
            this.pictLogo.Location = new System.Drawing.Point(16, 8);
            this.pictLogo.Name = "pictLogo";
            this.pictLogo.Size = new System.Drawing.Size(136, 42);
            this.pictLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictLogo.TabIndex = 0;
            this.pictLogo.TabStop = false;
            //
            // visionCard
            //
            this.visionCard.BorderColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.visionCard.Controls.Add(this.viewportTopBar);
            this.visionCard.Controls.Add(this.pictOnline);
            this.visionCard.CornerRadius = 12;
            this.visionCard.FillColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.visionCard.Location = new System.Drawing.Point(16, 74);
            this.visionCard.Name = "visionCard";
            this.visionCard.Size = new System.Drawing.Size(700, 508);
            this.visionCard.TabIndex = 1;
            //
            // viewportTopBar
            //
            this.viewportTopBar.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.viewportTopBar.Controls.Add(this.btnDepth);
            this.viewportTopBar.Controls.Add(this.btnRgb);
            this.viewportTopBar.Controls.Add(this.lblViewMode);
            this.viewportTopBar.Location = new System.Drawing.Point(12, 2);
            this.viewportTopBar.Name = "viewportTopBar";
            this.viewportTopBar.Size = new System.Drawing.Size(676, 40);
            this.viewportTopBar.TabIndex = 1;
            //
            // btnDepth
            //
            this.btnDepth.ActiveBorderColor = System.Drawing.Color.FromArgb(59, 130, 246);
            this.btnDepth.ActiveBorderThickness = 1F;
            this.btnDepth.ActiveFillColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnDepth.ActiveTextColor = System.Drawing.Color.White;
            this.btnDepth.BorderColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnDepth.CornerRadius = 7;
            this.btnDepth.FillColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.btnDepth.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnDepth.HoverColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnDepth.HoverTextColor = System.Drawing.Color.White;
            this.btnDepth.Location = new System.Drawing.Point(569, 6);
            this.btnDepth.Name = "btnDepth";
            this.btnDepth.Size = new System.Drawing.Size(104, 28);
            this.btnDepth.TabIndex = 1;
            this.btnDepth.Text = "深度 Depth";
            this.btnDepth.TextColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnDepth.UseVisualStyleBackColor = false;
            this.btnDepth.Click += new System.EventHandler(this.ViewMode_Click);
            //
            // btnRgb
            //
            this.btnRgb.ActiveBorderColor = System.Drawing.Color.FromArgb(59, 130, 246);
            this.btnRgb.ActiveBorderThickness = 1F;
            this.btnRgb.ActiveFillColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnRgb.ActiveTextColor = System.Drawing.Color.White;
            this.btnRgb.BorderColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnRgb.CornerRadius = 7;
            this.btnRgb.FillColor = System.Drawing.Color.FromArgb(30, 41, 59);
            this.btnRgb.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnRgb.HoverColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnRgb.HoverTextColor = System.Drawing.Color.White;
            this.btnRgb.Location = new System.Drawing.Point(465, 6);
            this.btnRgb.Name = "btnRgb";
            this.btnRgb.Size = new System.Drawing.Size(98, 28);
            this.btnRgb.TabIndex = 0;
            this.btnRgb.Text = "彩色 RGB";
            this.btnRgb.TextColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnRgb.UseVisualStyleBackColor = false;
            this.btnRgb.Click += new System.EventHandler(this.ViewMode_Click);
            //
            // lblViewMode
            //
            this.lblViewMode.BackColor = System.Drawing.Color.Transparent;
            this.lblViewMode.Font = new System.Drawing.Font("Microsoft YaHei UI", 9.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblViewMode.ForeColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.lblViewMode.Location = new System.Drawing.Point(5, 6);
            this.lblViewMode.Name = "lblViewMode";
            this.lblViewMode.Size = new System.Drawing.Size(240, 28);
            this.lblViewMode.TabIndex = 0;
            this.lblViewMode.Text = "实时彩色画面";
            this.lblViewMode.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // pictOnline
            //
            this.pictOnline.BackColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.pictOnline.Location = new System.Drawing.Point(30, 46);
            this.pictOnline.Name = "pictOnline";
            this.pictOnline.Size = new System.Drawing.Size(640, 456);
            this.pictOnline.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictOnline.TabIndex = 0;
            this.pictOnline.TabStop = false;
            this.pictOnline.Click += new System.EventHandler(this.pictOnline_Click);
            this.pictOnline.Paint += new System.Windows.Forms.PaintEventHandler(this.pictOnline_Paint);
            this.pictOnline.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pictOnline_MouseDown);
            this.pictOnline.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pictOnline_MouseMove);
            this.pictOnline.MouseUp += new System.Windows.Forms.MouseEventHandler(this.pictOnline_MouseUp);
            //
            // controlDock
            //
            this.controlDock.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.controlDock.Controls.Add(this.alertMessage);
            this.controlDock.Controls.Add(this.btnGetVolume);
            this.controlDock.Controls.Add(this.btnCal);
            this.controlDock.Controls.Add(this.btnCheckBack);
            this.controlDock.Controls.Add(this.btnCheckSafe);
            this.controlDock.CornerRadius = 12;
            this.controlDock.FillColor = System.Drawing.Color.White;
            this.controlDock.Location = new System.Drawing.Point(16, 594);
            this.controlDock.Name = "controlDock";
            this.controlDock.Size = new System.Drawing.Size(700, 70);
            this.controlDock.TabIndex = 2;
            //
            // alertMessage
            //
            this.alertMessage.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.alertMessage.ForeColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.alertMessage.Location = new System.Drawing.Point(442, 16);
            this.alertMessage.Name = "alertMessage";
            this.alertMessage.Size = new System.Drawing.Size(242, 38);
            this.alertMessage.Status = ContainerMeasurementSystem.ModernStatusKind.Info;
            this.alertMessage.TabIndex = 4;
            this.alertMessage.Text = "就绪";
            //
            // btnGetVolume
            //
            this.btnGetVolume.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnGetVolume.CornerRadius = 8;
            this.btnGetVolume.FillColor = System.Drawing.Color.White;
            this.btnGetVolume.HoverColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.btnGetVolume.HoverTextColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnGetVolume.Location = new System.Drawing.Point(328, 15);
            this.btnGetVolume.Name = "btnGetVolume";
            this.btnGetVolume.Size = new System.Drawing.Size(96, 40);
            this.btnGetVolume.TabIndex = 3;
            this.btnGetVolume.Text = "触发";
            this.btnGetVolume.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnGetVolume.UseVisualStyleBackColor = false;
            this.btnGetVolume.Click += new System.EventHandler(this.btnGetVolume_Click);
            //
            // btnCal
            //
            this.btnCal.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnCal.CornerRadius = 8;
            this.btnCal.FillColor = System.Drawing.Color.White;
            this.btnCal.HoverColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.btnCal.HoverTextColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnCal.Location = new System.Drawing.Point(224, 15);
            this.btnCal.Name = "btnCal";
            this.btnCal.Size = new System.Drawing.Size(96, 40);
            this.btnCal.TabIndex = 2;
            this.btnCal.Text = "平面标定";
            this.btnCal.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnCal.UseVisualStyleBackColor = false;
            this.btnCal.Click += new System.EventHandler(this.btnCal_Click);
            //
            // btnCheckBack
            //
            this.btnCheckBack.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnCheckBack.CornerRadius = 8;
            this.btnCheckBack.FillColor = System.Drawing.Color.White;
            this.btnCheckBack.HoverColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.btnCheckBack.HoverTextColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnCheckBack.Location = new System.Drawing.Point(120, 15);
            this.btnCheckBack.Name = "btnCheckBack";
            this.btnCheckBack.Size = new System.Drawing.Size(96, 40);
            this.btnCheckBack.TabIndex = 1;
            this.btnCheckBack.Text = "背景区域";
            this.btnCheckBack.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnCheckBack.UseVisualStyleBackColor = false;
            this.btnCheckBack.Click += new System.EventHandler(this.btnCheckBack_Click);
            //
            // btnCheckSafe
            //
            this.btnCheckSafe.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnCheckSafe.CornerRadius = 8;
            this.btnCheckSafe.FillColor = System.Drawing.Color.White;
            this.btnCheckSafe.HoverColor = System.Drawing.Color.FromArgb(239, 246, 255);
            this.btnCheckSafe.HoverTextColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnCheckSafe.Location = new System.Drawing.Point(16, 15);
            this.btnCheckSafe.Name = "btnCheckSafe";
            this.btnCheckSafe.Size = new System.Drawing.Size(96, 40);
            this.btnCheckSafe.TabIndex = 0;
            this.btnCheckSafe.Text = "检测区域";
            this.btnCheckSafe.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnCheckSafe.UseVisualStyleBackColor = false;
            this.btnCheckSafe.Click += new System.EventHandler(this.btnCheckSafe_Click);
            //
            // captureCard
            //
            this.captureCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.captureCard.Controls.Add(this.btnStop);
            this.captureCard.Controls.Add(this.btnStart);
            this.captureCard.CornerRadius = 12;
            this.captureCard.FillColor = System.Drawing.Color.White;
            this.captureCard.Location = new System.Drawing.Point(732, 74);
            this.captureCard.Name = "captureCard";
            this.captureCard.Size = new System.Drawing.Size(352, 72);
            this.captureCard.TabIndex = 3;
            //
            // btnStop
            //
            this.btnStop.BorderColor = System.Drawing.Color.FromArgb(245, 158, 11);
            this.btnStop.CornerRadius = 8;
            this.btnStop.FillColor = System.Drawing.Color.FromArgb(245, 158, 11);
            this.btnStop.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnStop.HoverColor = System.Drawing.Color.FromArgb(217, 119, 6);
            this.btnStop.HoverTextColor = System.Drawing.Color.White;
            this.btnStop.Location = new System.Drawing.Point(184, 14);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(152, 44);
            this.btnStop.TabIndex = 1;
            this.btnStop.Text = "停止采集";
            this.btnStop.TextColor = System.Drawing.Color.White;
            this.btnStop.UseVisualStyleBackColor = false;
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);
            //
            // btnStart
            //
            this.btnStart.BorderColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnStart.CornerRadius = 8;
            this.btnStart.FillColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnStart.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnStart.HoverColor = System.Drawing.Color.FromArgb(29, 78, 216);
            this.btnStart.HoverTextColor = System.Drawing.Color.White;
            this.btnStart.Location = new System.Drawing.Point(16, 14);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(152, 44);
            this.btnStart.TabIndex = 0;
            this.btnStart.Text = "开启采集";
            this.btnStart.TextColor = System.Drawing.Color.White;
            this.btnStart.UseVisualStyleBackColor = false;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            //
            // measurementCard
            //
            this.measurementCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.measurementCard.Controls.Add(this.latencyCard);
            this.measurementCard.Controls.Add(this.sizeCard);
            this.measurementCard.Controls.Add(this.volumeBar);
            this.measurementCard.Controls.Add(this.lblAmount);
            this.measurementCard.Controls.Add(this.lblVolumeTitle);
            this.measurementCard.Controls.Add(this.warnCard);
            this.measurementCard.Controls.Add(this.lblResultTitle);
            this.measurementCard.CornerRadius = 12;
            this.measurementCard.FillColor = System.Drawing.Color.White;
            this.measurementCard.Location = new System.Drawing.Point(732, 158);
            this.measurementCard.Name = "measurementCard";
            this.measurementCard.Size = new System.Drawing.Size(352, 318);
            this.measurementCard.TabIndex = 4;
            //
            // latencyCard
            //
            this.latencyCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.latencyCard.Controls.Add(this.lblTimeout);
            this.latencyCard.Controls.Add(this.lblLatencyTitle);
            this.latencyCard.CornerRadius = 8;
            this.latencyCard.FillColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.latencyCard.Location = new System.Drawing.Point(182, 218);
            this.latencyCard.Name = "latencyCard";
            this.latencyCard.Size = new System.Drawing.Size(152, 82);
            this.latencyCard.TabIndex = 6;
            //
            // lblTimeout
            //
            this.lblTimeout.AutoEllipsis = true;
            this.lblTimeout.BackColor = System.Drawing.Color.Transparent;
            this.lblTimeout.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeout.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblTimeout.Location = new System.Drawing.Point(10, 34);
            this.lblTimeout.Name = "lblTimeout";
            this.lblTimeout.Size = new System.Drawing.Size(132, 34);
            this.lblTimeout.TabIndex = 1;
            this.lblTimeout.Text = "— ms";
            this.lblTimeout.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblLatencyTitle
            //
            this.lblLatencyTitle.AutoEllipsis = true;
            this.lblLatencyTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblLatencyTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblLatencyTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblLatencyTitle.Location = new System.Drawing.Point(10, 9);
            this.lblLatencyTitle.Name = "lblLatencyTitle";
            this.lblLatencyTitle.Size = new System.Drawing.Size(132, 22);
            this.lblLatencyTitle.TabIndex = 0;
            this.lblLatencyTitle.Text = "处理耗时";
            //
            // sizeCard
            //
            this.sizeCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.sizeCard.Controls.Add(this.lblSize);
            this.sizeCard.Controls.Add(this.lblSizeTitle);
            this.sizeCard.CornerRadius = 8;
            this.sizeCard.FillColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.sizeCard.Location = new System.Drawing.Point(18, 218);
            this.sizeCard.Name = "sizeCard";
            this.sizeCard.Size = new System.Drawing.Size(152, 82);
            this.sizeCard.TabIndex = 5;
            //
            // lblSize
            //
            this.lblSize.AutoEllipsis = true;
            this.lblSize.BackColor = System.Drawing.Color.Transparent;
            this.lblSize.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblSize.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblSize.Location = new System.Drawing.Point(10, 34);
            this.lblSize.Name = "lblSize";
            this.lblSize.Size = new System.Drawing.Size(132, 34);
            this.lblSize.TabIndex = 1;
            this.lblSize.Text = "— × —";
            this.lblSize.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblSizeTitle
            //
            this.lblSizeTitle.AutoEllipsis = true;
            this.lblSizeTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblSizeTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblSizeTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSizeTitle.Location = new System.Drawing.Point(10, 9);
            this.lblSizeTitle.Name = "lblSizeTitle";
            this.lblSizeTitle.Size = new System.Drawing.Size(132, 22);
            this.lblSizeTitle.TabIndex = 0;
            this.lblSizeTitle.Text = "实测尺寸";
            //
            // volumeBar
            //
            this.volumeBar.BackColor = System.Drawing.Color.Transparent;
            this.volumeBar.Location = new System.Drawing.Point(18, 187);
            this.volumeBar.Name = "volumeBar";
            this.volumeBar.Size = new System.Drawing.Size(316, 18);
            this.volumeBar.TabIndex = 4;
            this.volumeBar.Value = 0F;
            //
            // lblAmount
            //
            this.lblAmount.BackColor = System.Drawing.Color.Transparent;
            this.lblAmount.Font = new System.Drawing.Font("Segoe UI", 34F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAmount.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblAmount.Location = new System.Drawing.Point(14, 134);
            this.lblAmount.Name = "lblAmount";
            this.lblAmount.Size = new System.Drawing.Size(322, 52);
            this.lblAmount.TabIndex = 3;
            this.lblAmount.Text = "0 %";
            this.lblAmount.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblVolumeTitle
            //
            this.lblVolumeTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblVolumeTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblVolumeTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblVolumeTitle.Location = new System.Drawing.Point(18, 112);
            this.lblVolumeTitle.Name = "lblVolumeTitle";
            this.lblVolumeTitle.Size = new System.Drawing.Size(316, 22);
            this.lblVolumeTitle.TabIndex = 2;
            this.lblVolumeTitle.Text = "当前容积";
            //
            // warnCard
            //
            this.warnCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.warnCard.Controls.Add(this.lblWarn);
            this.warnCard.CornerRadius = 10;
            this.warnCard.FillColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.warnCard.Location = new System.Drawing.Point(18, 40);
            this.warnCard.Name = "warnCard";
            this.warnCard.Size = new System.Drawing.Size(316, 66);
            this.warnCard.TabIndex = 1;
            //
            // lblWarn
            //
            this.lblWarn.BackColor = System.Drawing.Color.Transparent;
            this.lblWarn.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblWarn.Font = new System.Drawing.Font("Microsoft YaHei UI", 22F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblWarn.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblWarn.Location = new System.Drawing.Point(0, 0);
            this.lblWarn.Name = "lblWarn";
            this.lblWarn.Size = new System.Drawing.Size(316, 66);
            this.lblWarn.TabIndex = 0;
            this.lblWarn.Text = "待测";
            this.lblWarn.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            //
            // lblResultTitle
            //
            this.lblResultTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblResultTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblResultTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblResultTitle.Location = new System.Drawing.Point(18, 11);
            this.lblResultTitle.Name = "lblResultTitle";
            this.lblResultTitle.Size = new System.Drawing.Size(316, 24);
            this.lblResultTitle.TabIndex = 0;
            this.lblResultTitle.Text = "实时检测结果";
            //
            // deviceCard
            //
            this.deviceCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.deviceCard.Controls.Add(this.lblServerInfo);
            this.deviceCard.Controls.Add(this.lblServerTitle);
            this.deviceCard.Controls.Add(this.lblDeviceNo);
            this.deviceCard.Controls.Add(this.lblStationTitle);
            this.deviceCard.Controls.Add(this.lblSoftWare);
            this.deviceCard.Controls.Add(this.lblSdkTitle);
            this.deviceCard.Controls.Add(this.lblSerialNo);
            this.deviceCard.Controls.Add(this.lblSerialTitle);
            this.deviceCard.Controls.Add(this.lblDeviceTitle);
            this.deviceCard.CornerRadius = 12;
            this.deviceCard.FillColor = System.Drawing.Color.White;
            this.deviceCard.Location = new System.Drawing.Point(732, 488);
            this.deviceCard.Name = "deviceCard";
            this.deviceCard.Size = new System.Drawing.Size(352, 176);
            this.deviceCard.TabIndex = 5;
            //
            // lblServerInfo
            //
            this.lblServerInfo.AutoEllipsis = true;
            this.lblServerInfo.BackColor = System.Drawing.Color.Transparent;
            this.lblServerInfo.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblServerInfo.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblServerInfo.Location = new System.Drawing.Point(136, 140);
            this.lblServerInfo.Name = "lblServerInfo";
            this.lblServerInfo.Size = new System.Drawing.Size(198, 22);
            this.lblServerInfo.TabIndex = 8;
            this.lblServerInfo.Text = "未配置";
            this.lblServerInfo.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblServerTitle
            //
            this.lblServerTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblServerTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblServerTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblServerTitle.Location = new System.Drawing.Point(18, 140);
            this.lblServerTitle.Name = "lblServerTitle";
            this.lblServerTitle.Size = new System.Drawing.Size(114, 22);
            this.lblServerTitle.TabIndex = 7;
            this.lblServerTitle.Text = "上报服务";
            this.lblServerTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblDeviceNo
            //
            this.lblDeviceNo.AutoEllipsis = true;
            this.lblDeviceNo.BackColor = System.Drawing.Color.Transparent;
            this.lblDeviceNo.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDeviceNo.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblDeviceNo.Location = new System.Drawing.Point(136, 111);
            this.lblDeviceNo.Name = "lblDeviceNo";
            this.lblDeviceNo.Size = new System.Drawing.Size(198, 22);
            this.lblDeviceNo.TabIndex = 6;
            this.lblDeviceNo.Text = "101";
            this.lblDeviceNo.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblStationTitle
            //
            this.lblStationTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblStationTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblStationTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblStationTitle.Location = new System.Drawing.Point(18, 111);
            this.lblStationTitle.Name = "lblStationTitle";
            this.lblStationTitle.Size = new System.Drawing.Size(114, 22);
            this.lblStationTitle.TabIndex = 5;
            this.lblStationTitle.Text = "工作台号";
            this.lblStationTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblSoftWare
            //
            this.lblSoftWare.AutoEllipsis = true;
            this.lblSoftWare.BackColor = System.Drawing.Color.Transparent;
            this.lblSoftWare.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblSoftWare.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblSoftWare.Location = new System.Drawing.Point(136, 82);
            this.lblSoftWare.Name = "lblSoftWare";
            this.lblSoftWare.Size = new System.Drawing.Size(198, 22);
            this.lblSoftWare.TabIndex = 4;
            this.lblSoftWare.Text = "—";
            this.lblSoftWare.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblSdkTitle
            //
            this.lblSdkTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblSdkTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblSdkTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSdkTitle.Location = new System.Drawing.Point(18, 82);
            this.lblSdkTitle.Name = "lblSdkTitle";
            this.lblSdkTitle.Size = new System.Drawing.Size(114, 22);
            this.lblSdkTitle.TabIndex = 3;
            this.lblSdkTitle.Text = "SDK 版本";
            this.lblSdkTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblSerialNo
            //
            this.lblSerialNo.AutoEllipsis = true;
            this.lblSerialNo.BackColor = System.Drawing.Color.Transparent;
            this.lblSerialNo.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblSerialNo.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblSerialNo.Location = new System.Drawing.Point(136, 53);
            this.lblSerialNo.Name = "lblSerialNo";
            this.lblSerialNo.Size = new System.Drawing.Size(198, 22);
            this.lblSerialNo.TabIndex = 2;
            this.lblSerialNo.Text = "—";
            this.lblSerialNo.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // lblSerialTitle
            //
            this.lblSerialTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblSerialTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 8.5F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblSerialTitle.ForeColor = System.Drawing.Color.FromArgb(100, 116, 139);
            this.lblSerialTitle.Location = new System.Drawing.Point(18, 53);
            this.lblSerialTitle.Name = "lblSerialTitle";
            this.lblSerialTitle.Size = new System.Drawing.Size(114, 22);
            this.lblSerialTitle.TabIndex = 1;
            this.lblSerialTitle.Text = "相机序列";
            this.lblSerialTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // lblDeviceTitle
            //
            this.lblDeviceTitle.BackColor = System.Drawing.Color.Transparent;
            this.lblDeviceTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.lblDeviceTitle.ForeColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.lblDeviceTitle.Location = new System.Drawing.Point(18, 12);
            this.lblDeviceTitle.Name = "lblDeviceTitle";
            this.lblDeviceTitle.Size = new System.Drawing.Size(316, 24);
            this.lblDeviceTitle.TabIndex = 0;
            this.lblDeviceTitle.Text = "设备信息";
            //
            // notifyIcon
            //
            this.notifyIcon.Text = "集装箱测量系统正在后台运行";
            this.notifyIcon.MouseClick += new System.Windows.Forms.MouseEventHandler(this.notifyIcon_MouseClick);
            //
            // clockTimer
            //
            this.clockTimer.Enabled = true;
            this.clockTimer.Interval = 1000;
            this.clockTimer.Tick += new System.EventHandler(this.ClockTimer_Tick);
            //
            // FormStart
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
            this.ClientSize = new System.Drawing.Size(1100, 680);
            this.Controls.Add(this.deviceCard);
            this.Controls.Add(this.measurementCard);
            this.Controls.Add(this.captureCard);
            this.Controls.Add(this.controlDock);
            this.Controls.Add(this.visionCard);
            this.Controls.Add(this.windowBar);
            this.DoubleBuffered = true;
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MaximizeBox = false;
            this.Name = "FormStart";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "CMS";
            this.Load += new System.EventHandler(this.FormStart_Load);
            this.windowBar.ResumeLayout(false);
            this.versionCard.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictLogo)).EndInit();
            this.visionCard.ResumeLayout(false);
            this.viewportTopBar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictOnline)).EndInit();
            this.controlDock.ResumeLayout(false);
            this.captureCard.ResumeLayout(false);
            this.measurementCard.ResumeLayout(false);
            this.latencyCard.ResumeLayout(false);
            this.sizeCard.ResumeLayout(false);
            this.warnCard.ResumeLayout(false);
            this.deviceCard.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.Panel windowBar;
        private System.Windows.Forms.Panel headerBottomBorder;
        private ModernButton btn_close;
        private ModernButton btn_help;
        private ModernButton btn_setting;
        private ModernButton btn_lang;
        private System.Windows.Forms.Label lblClockDate;
        private System.Windows.Forms.Label lblClockTime;
        private RoundedCard versionCard;
        private System.Windows.Forms.Label lblVersion;
        private System.Windows.Forms.Label lblAppTitle;
        private System.Windows.Forms.Panel headerDivider;
        private System.Windows.Forms.PictureBox pictLogo;
        private RoundedCard visionCard;
        private System.Windows.Forms.Panel viewportTopBar;
        private ModernButton btnDepth;
        private ModernButton btnRgb;
        private System.Windows.Forms.Label lblViewMode;
        private System.Windows.Forms.PictureBox pictOnline;
        private RoundedCard controlDock;
        private ModernStatusBanner alertMessage;
        private ModernButton btnGetVolume;
        private ModernButton btnCal;
        private ModernButton btnCheckBack;
        private ModernButton btnCheckSafe;
        private RoundedCard captureCard;
        private ModernButton btnStop;
        private ModernButton btnStart;
        private RoundedCard measurementCard;
        private RoundedCard latencyCard;
        private System.Windows.Forms.Label lblTimeout;
        private System.Windows.Forms.Label lblLatencyTitle;
        private RoundedCard sizeCard;
        private System.Windows.Forms.Label lblSize;
        private System.Windows.Forms.Label lblSizeTitle;
        private ModernProgressBar volumeBar;
        private System.Windows.Forms.Label lblAmount;
        private System.Windows.Forms.Label lblVolumeTitle;
        private RoundedCard warnCard;
        private System.Windows.Forms.Label lblWarn;
        private System.Windows.Forms.Label lblResultTitle;
        private RoundedCard deviceCard;
        private System.Windows.Forms.Label lblServerInfo;
        private System.Windows.Forms.Label lblServerTitle;
        private System.Windows.Forms.Label lblDeviceNo;
        private System.Windows.Forms.Label lblStationTitle;
        private System.Windows.Forms.Label lblSoftWare;
        private System.Windows.Forms.Label lblSdkTitle;
        private System.Windows.Forms.Label lblSerialNo;
        private System.Windows.Forms.Label lblSerialTitle;
        private System.Windows.Forms.Label lblDeviceTitle;
        private System.Windows.Forms.NotifyIcon notifyIcon;
        private System.Windows.Forms.Timer clockTimer;
    }
}
