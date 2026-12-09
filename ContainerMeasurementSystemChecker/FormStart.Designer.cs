namespace ContainerMeasurementSystem
{
    partial class FormStart
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows 窗体设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(FormStart));
            this.notifyIcon = new System.Windows.Forms.NotifyIcon(this.components);
            this.panel4 = new AntdUI.Panel();
            this.btnSwitch = new AntdUI.Button();
            this.pictOnline = new System.Windows.Forms.PictureBox();
            this.btnCheckSafe = new AntdUI.Button();
            this.alertMessage = new AntdUI.Alert();
            this.btnCal = new AntdUI.Button();
            this.panel2 = new AntdUI.Panel();
            this.btnGetVolume = new AntdUI.Button();
            this.btnCheckBack = new AntdUI.Button();
            this.btnStart = new AntdUI.Button();
            this.btnStop = new AntdUI.Button();
            this.divider1 = new AntdUI.Divider();
            this.lblAmount = new AntdUI.Label();
            this.lblWarn = new AntdUI.Label();
            this.divider2 = new AntdUI.Divider();
            this.panel1 = new AntdUI.Panel();
            this.lblSize = new AntdUI.Label();
            this.lblTimeout = new AntdUI.Label();
            this.lblSoftWare = new AntdUI.Label();
            this.lblSerialNo = new AntdUI.Label();
            this.label2 = new AntdUI.Label();
            this.label1 = new AntdUI.Label();
            this.divider3 = new AntdUI.Divider();
            this.windowBar = new AntdUI.PageHeader();
            this.lblVersion = new AntdUI.Label();
            this.btn_lang = new AntdUI.Button();
            this.btn_help = new AntdUI.Button();
            this.labelTime1 = new AntdUI.LabelTime();
            this.pictLogo = new System.Windows.Forms.PictureBox();
            this.btn_setting = new AntdUI.Button();
            this.panel4.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictOnline)).BeginInit();
            this.panel2.SuspendLayout();
            this.panel1.SuspendLayout();
            this.windowBar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.pictLogo)).BeginInit();
            this.SuspendLayout();
            // 
            // panel4
            // 
            this.panel4.Controls.Add(this.btnSwitch);
            this.panel4.Controls.Add(this.pictOnline);
            this.panel4.Location = new System.Drawing.Point(7, 63);
            this.panel4.Name = "panel4";
            this.panel4.Padding = new System.Windows.Forms.Padding(10);
            this.panel4.Size = new System.Drawing.Size(658, 501);
            this.panel4.TabIndex = 35;
            this.panel4.Text = "panel4";
            // 
            // btnSwitch
            // 
            this.btnSwitch.BackActive = System.Drawing.Color.FromArgb(((int)(((byte)(33)))), ((int)(((byte)(150)))), ((int)(((byte)(243)))));
            this.btnSwitch.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(22)))), ((int)(((byte)(119)))), ((int)(((byte)(255)))));
            this.btnSwitch.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnSwitch.IconSvg = "DotChartOutlined";
            this.btnSwitch.Location = new System.Drawing.Point(601, 10);
            this.btnSwitch.Margin = new System.Windows.Forms.Padding(0);
            this.btnSwitch.Name = "btnSwitch";
            this.btnSwitch.Shape = AntdUI.TShape.Circle;
            this.btnSwitch.Size = new System.Drawing.Size(43, 50);
            this.btnSwitch.TabIndex = 12;
            this.btnSwitch.Type = AntdUI.TTypeMini.Primary;
            this.btnSwitch.Click += new System.EventHandler(this.btnSwitch_Click);
            // 
            // pictOnline
            // 
            this.pictOnline.Image = global::ContainerMeasurementSystem.Properties.Resources.icon_logo;
            this.pictOnline.Location = new System.Drawing.Point(5, 9);
            this.pictOnline.Name = "pictOnline";
            this.pictOnline.Size = new System.Drawing.Size(640, 480);
            this.pictOnline.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictOnline.TabIndex = 0;
            this.pictOnline.TabStop = false;
            this.pictOnline.Click += new System.EventHandler(this.pictOnline_Click);
            this.pictOnline.Paint += new System.Windows.Forms.PaintEventHandler(this.pictOnline_Paint);
            this.pictOnline.MouseDown += new System.Windows.Forms.MouseEventHandler(this.pictOnline_MouseDown);
            this.pictOnline.MouseMove += new System.Windows.Forms.MouseEventHandler(this.pictOnline_MouseMove);
            this.pictOnline.MouseUp += new System.Windows.Forms.MouseEventHandler(this.pictOnline_MouseUp);
            // 
            // btnCheckSafe
            // 
            this.btnCheckSafe.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCheckSafe.Location = new System.Drawing.Point(13, 20);
            this.btnCheckSafe.Name = "btnCheckSafe";
            this.btnCheckSafe.Size = new System.Drawing.Size(128, 44);
            this.btnCheckSafe.TabIndex = 52;
            this.btnCheckSafe.Text = "检测区域";
            this.btnCheckSafe.Type = AntdUI.TTypeMini.Primary;
            this.btnCheckSafe.Click += new System.EventHandler(this.btnCheckSafe_Click);
            // 
            // alertMessage
            // 
            this.alertMessage.BackColor = System.Drawing.Color.Transparent;
            this.alertMessage.Font = new System.Drawing.Font("幼圆", 13F, System.Drawing.FontStyle.Bold);
            this.alertMessage.Icon = AntdUI.TType.Warn;
            this.alertMessage.Location = new System.Drawing.Point(529, 20);
            this.alertMessage.LoopSpeed = 20;
            this.alertMessage.Name = "alertMessage";
            this.alertMessage.Size = new System.Drawing.Size(387, 44);
            this.alertMessage.TabIndex = 58;
            this.alertMessage.Text = "暂无警告";
            // 
            // btnCal
            // 
            this.btnCal.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCal.Location = new System.Drawing.Point(269, 20);
            this.btnCal.Name = "btnCal";
            this.btnCal.Size = new System.Drawing.Size(128, 44);
            this.btnCal.TabIndex = 61;
            this.btnCal.Text = "平面标定";
            this.btnCal.Type = AntdUI.TTypeMini.Warn;
            this.btnCal.Click += new System.EventHandler(this.btnCal_Click);
            // 
            // panel2
            // 
            this.panel2.Controls.Add(this.btnGetVolume);
            this.panel2.Controls.Add(this.btnCheckBack);
            this.panel2.Controls.Add(this.btnCal);
            this.panel2.Controls.Add(this.alertMessage);
            this.panel2.Controls.Add(this.btnCheckSafe);
            this.panel2.Location = new System.Drawing.Point(12, 570);
            this.panel2.Name = "panel2";
            this.panel2.Padding = new System.Windows.Forms.Padding(10);
            this.panel2.Size = new System.Drawing.Size(914, 76);
            this.panel2.TabIndex = 37;
            this.panel2.Text = "panel2";
            // 
            // btnGetVolume
            // 
            this.btnGetVolume.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnGetVolume.Location = new System.Drawing.Point(403, 19);
            this.btnGetVolume.Name = "btnGetVolume";
            this.btnGetVolume.Size = new System.Drawing.Size(108, 44);
            this.btnGetVolume.TabIndex = 63;
            this.btnGetVolume.Text = "触发";
            this.btnGetVolume.Type = AntdUI.TTypeMini.Info;
            this.btnGetVolume.Click += new System.EventHandler(this.btnGetVolume_Click);
            // 
            // btnCheckBack
            // 
            this.btnCheckBack.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnCheckBack.Location = new System.Drawing.Point(141, 20);
            this.btnCheckBack.Name = "btnCheckBack";
            this.btnCheckBack.Size = new System.Drawing.Size(128, 44);
            this.btnCheckBack.TabIndex = 62;
            this.btnCheckBack.Text = "背景区域";
            this.btnCheckBack.Type = AntdUI.TTypeMini.Success;
            this.btnCheckBack.Click += new System.EventHandler(this.btnCheckBack_Click);
            // 
            // btnStart
            // 
            this.btnStart.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnStart.Location = new System.Drawing.Point(33, 14);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(106, 50);
            this.btnStart.TabIndex = 11;
            this.btnStart.Text = "开启";
            this.btnStart.Type = AntdUI.TTypeMini.Success;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // btnStop
            // 
            this.btnStop.Enabled = false;
            this.btnStop.Font = new System.Drawing.Font("Segoe UI", 15F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnStop.Location = new System.Drawing.Point(145, 14);
            this.btnStop.Name = "btnStop";
            this.btnStop.Size = new System.Drawing.Size(102, 50);
            this.btnStop.TabIndex = 12;
            this.btnStop.Text = "关闭";
            this.btnStop.Type = AntdUI.TTypeMini.Warn;
            this.btnStop.Click += new System.EventHandler(this.btnStop_Click);
            // 
            // divider1
            // 
            this.divider1.BackColor = System.Drawing.Color.Transparent;
            this.divider1.BadgeAlign = AntdUI.TAlignFrom.TL;
            this.divider1.BadgeBack = System.Drawing.SystemColors.ActiveCaptionText;
            this.divider1.BadgeOffsetX = 5;
            this.divider1.BadgeOffsetY = 0;
            this.divider1.BadgeSize = 1F;
            this.divider1.BadgeSvg = "CodeSandboxOutlined";
            this.divider1.Font = new System.Drawing.Font("Segoe UI", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.divider1.Location = new System.Drawing.Point(13, 214);
            this.divider1.Name = "divider1";
            this.divider1.Orientation = AntdUI.TOrientation.Left;
            this.divider1.Size = new System.Drawing.Size(244, 26);
            this.divider1.TabIndex = 50;
            this.divider1.Text = "当前容积";
            this.divider1.TextPadding = 1.2F;
            this.divider1.Thickness = 4F;
            // 
            // lblAmount
            // 
            this.lblAmount.BackColor = System.Drawing.Color.Transparent;
            this.lblAmount.BadgeAlign = AntdUI.TAlignFrom.TL;
            this.lblAmount.BadgeBack = System.Drawing.Color.Blue;
            this.lblAmount.BadgeSize = 2F;
            this.lblAmount.BadgeSvg = "";
            this.lblAmount.Font = new System.Drawing.Font("Segoe UI", 26.25F, System.Drawing.FontStyle.Bold);
            this.lblAmount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(24)))), ((int)(((byte)(144)))), ((int)(((byte)(255)))));
            this.lblAmount.Location = new System.Drawing.Point(33, 269);
            this.lblAmount.Name = "lblAmount";
            this.lblAmount.Size = new System.Drawing.Size(198, 51);
            this.lblAmount.TabIndex = 51;
            this.lblAmount.Text = "0%";
            this.lblAmount.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblWarn
            // 
            this.lblWarn.BackColor = System.Drawing.Color.Transparent;
            this.lblWarn.BadgeAlign = AntdUI.TAlignFrom.TL;
            this.lblWarn.BadgeBack = System.Drawing.Color.Blue;
            this.lblWarn.BadgeSize = 2F;
            this.lblWarn.BadgeSvg = "";
            this.lblWarn.Font = new System.Drawing.Font("Segoe UI", 26.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblWarn.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(76)))), ((int)(((byte)(175)))), ((int)(((byte)(80)))));
            this.lblWarn.Location = new System.Drawing.Point(118, 427);
            this.lblWarn.Name = "lblWarn";
            this.lblWarn.Size = new System.Drawing.Size(116, 51);
            this.lblWarn.TabIndex = 52;
            this.lblWarn.Text = "正常";
            this.lblWarn.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // divider2
            // 
            this.divider2.BackColor = System.Drawing.Color.Transparent;
            this.divider2.BadgeAlign = AntdUI.TAlignFrom.TL;
            this.divider2.BadgeBack = System.Drawing.SystemColors.ActiveCaptionText;
            this.divider2.BadgeOffsetX = 5;
            this.divider2.BadgeOffsetY = 0;
            this.divider2.BadgeSize = 1F;
            this.divider2.BadgeSvg = "CodeSandboxOutlined";
            this.divider2.Font = new System.Drawing.Font("Segoe UI", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.divider2.Location = new System.Drawing.Point(13, 372);
            this.divider2.Name = "divider2";
            this.divider2.Orientation = AntdUI.TOrientation.Left;
            this.divider2.Size = new System.Drawing.Size(244, 26);
            this.divider2.TabIndex = 53;
            this.divider2.Text = "状态";
            this.divider2.TextPadding = 1.2F;
            this.divider2.Thickness = 4F;
            // 
            // panel1
            // 
            this.panel1.Controls.Add(this.lblSize);
            this.panel1.Controls.Add(this.lblTimeout);
            this.panel1.Controls.Add(this.lblSoftWare);
            this.panel1.Controls.Add(this.lblSerialNo);
            this.panel1.Controls.Add(this.label2);
            this.panel1.Controls.Add(this.label1);
            this.panel1.Controls.Add(this.divider3);
            this.panel1.Controls.Add(this.divider2);
            this.panel1.Controls.Add(this.lblWarn);
            this.panel1.Controls.Add(this.lblAmount);
            this.panel1.Controls.Add(this.divider1);
            this.panel1.Controls.Add(this.btnStop);
            this.panel1.Controls.Add(this.btnStart);
            this.panel1.Location = new System.Drawing.Point(658, 63);
            this.panel1.Name = "panel1";
            this.panel1.Padding = new System.Windows.Forms.Padding(10);
            this.panel1.Size = new System.Drawing.Size(260, 489);
            this.panel1.TabIndex = 36;
            this.panel1.Text = "panel1";
            // 
            // lblSize
            // 
            this.lblSize.Location = new System.Drawing.Point(182, 326);
            this.lblSize.Name = "lblSize";
            this.lblSize.Size = new System.Drawing.Size(75, 23);
            this.lblSize.TabIndex = 60;
            this.lblSize.Text = "";
            // 
            // lblTimeout
            // 
            this.lblTimeout.Location = new System.Drawing.Point(182, 185);
            this.lblTimeout.Name = "lblTimeout";
            this.lblTimeout.Size = new System.Drawing.Size(75, 23);
            this.lblTimeout.TabIndex = 59;
            this.lblTimeout.Text = "";
            // 
            // lblSoftWare
            // 
            this.lblSoftWare.Location = new System.Drawing.Point(107, 149);
            this.lblSoftWare.Name = "lblSoftWare";
            this.lblSoftWare.Size = new System.Drawing.Size(140, 23);
            this.lblSoftWare.TabIndex = 58;
            this.lblSoftWare.Text = "";
            // 
            // lblSerialNo
            // 
            this.lblSerialNo.Location = new System.Drawing.Point(107, 111);
            this.lblSerialNo.Name = "lblSerialNo";
            this.lblSerialNo.Size = new System.Drawing.Size(140, 23);
            this.lblSerialNo.TabIndex = 57;
            this.lblSerialNo.Text = "";
            // 
            // label2
            // 
            this.label2.Location = new System.Drawing.Point(16, 149);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(75, 23);
            this.label2.TabIndex = 56;
            this.label2.Text = "软件版本";
            // 
            // label1
            // 
            this.label1.Location = new System.Drawing.Point(16, 111);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(75, 23);
            this.label1.TabIndex = 55;
            this.label1.Text = "相机序列";
            // 
            // divider3
            // 
            this.divider3.BackColor = System.Drawing.Color.Transparent;
            this.divider3.BadgeAlign = AntdUI.TAlignFrom.TL;
            this.divider3.BadgeBack = System.Drawing.SystemColors.ActiveCaptionText;
            this.divider3.BadgeOffsetX = 5;
            this.divider3.BadgeOffsetY = 0;
            this.divider3.BadgeSize = 1F;
            this.divider3.BadgeSvg = "CodeSandboxOutlined";
            this.divider3.Font = new System.Drawing.Font("Segoe UI", 14.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.divider3.Location = new System.Drawing.Point(13, 70);
            this.divider3.Name = "divider3";
            this.divider3.Orientation = AntdUI.TOrientation.Left;
            this.divider3.Size = new System.Drawing.Size(244, 26);
            this.divider3.TabIndex = 54;
            this.divider3.Text = "相机信息";
            this.divider3.TextPadding = 1.2F;
            this.divider3.Thickness = 4F;
            // 
            // windowBar
            // 
            this.windowBar.BackColor = System.Drawing.Color.Transparent;
            this.windowBar.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.windowBar.CloseSize = 60;
            this.windowBar.Controls.Add(this.lblVersion);
            this.windowBar.Controls.Add(this.btn_lang);
            this.windowBar.Controls.Add(this.btn_help);
            this.windowBar.Controls.Add(this.labelTime1);
            this.windowBar.Controls.Add(this.pictLogo);
            this.windowBar.Controls.Add(this.btn_setting);
            this.windowBar.DividerMargin = 3;
            this.windowBar.DividerShow = true;
            this.windowBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.windowBar.Font = new System.Drawing.Font("Arial", 24F);
            this.windowBar.Location = new System.Drawing.Point(0, 0);
            this.windowBar.MaximizeBox = false;
            this.windowBar.Name = "windowBar";
            this.windowBar.Size = new System.Drawing.Size(940, 64);
            this.windowBar.TabIndex = 38;
            this.windowBar.Text = "  ";
            // 
            // lblVersion
            // 
            this.lblVersion.Font = new System.Drawing.Font("Arial", 12F);
            this.lblVersion.Location = new System.Drawing.Point(192, 35);
            this.lblVersion.Name = "lblVersion";
            this.lblVersion.Size = new System.Drawing.Size(102, 22);
            this.lblVersion.TabIndex = 57;
            this.lblVersion.Text = "18.17.09.25";
            // 
            // btn_lang
            //
            this.btn_lang.Dock = System.Windows.Forms.DockStyle.Right;
            this.btn_lang.Font = new System.Drawing.Font("Segoe UI", 13F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btn_lang.Ghost = true;
            this.btn_lang.Location = new System.Drawing.Point(722, 0);
            this.btn_lang.Name = "btn_lang";
            this.btn_lang.Radius = 0;
            this.btn_lang.Size = new System.Drawing.Size(74, 64);
            this.btn_lang.TabIndex = 25;
            this.btn_lang.Text = "EN";
            this.btn_lang.WaveSize = 0;
            this.btn_lang.Click += new System.EventHandler(this.btn_lang_Click);
            //
            // btn_help
            // 
            this.btn_help.Dock = System.Windows.Forms.DockStyle.Right;
            this.btn_help.Font = new System.Drawing.Font("Arial", 24F);
            this.btn_help.Ghost = true;
            this.btn_help.IconSvg = "MinusOutlined";
            this.btn_help.Location = new System.Drawing.Point(796, 0);
            this.btn_help.Name = "btn_help";
            this.btn_help.Radius = 0;
            this.btn_help.Size = new System.Drawing.Size(72, 64);
            this.btn_help.TabIndex = 24;
            this.btn_help.WaveSize = 0;
            this.btn_help.Click += new System.EventHandler(this.btn_help_Click);
            //
            // notifyIcon
            //
            this.notifyIcon.MouseClick += new System.Windows.Forms.MouseEventHandler(this.notifyIcon_MouseClick);
            // 
            // labelTime1
            // 
            this.labelTime1.Location = new System.Drawing.Point(411, 3);
            this.labelTime1.Name = "labelTime1";
            this.labelTime1.Size = new System.Drawing.Size(240, 58);
            this.labelTime1.TabIndex = 23;
            this.labelTime1.Text = "labelTime1";
            // 
            // pictLogo
            // 
            this.pictLogo.BackColor = System.Drawing.Color.Transparent;
            this.pictLogo.ErrorImage = ((System.Drawing.Image)(resources.GetObject("pictLogo.ErrorImage")));
            this.pictLogo.Image = global::ContainerMeasurementSystem.Properties.Resources.logo_dws2;
            this.pictLogo.Location = new System.Drawing.Point(13, 3);
            this.pictLogo.Name = "pictLogo";
            this.pictLogo.Size = new System.Drawing.Size(173, 60);
            this.pictLogo.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.pictLogo.TabIndex = 21;
            this.pictLogo.TabStop = false;
            // 
            // btn_setting
            // 
            this.btn_setting.Dock = System.Windows.Forms.DockStyle.Right;
            this.btn_setting.Font = new System.Drawing.Font("Arial", 24F);
            this.btn_setting.Ghost = true;
            this.btn_setting.IconSvg = "SettingOutlined";
            this.btn_setting.Location = new System.Drawing.Point(868, 0);
            this.btn_setting.Name = "btn_setting";
            this.btn_setting.Radius = 0;
            this.btn_setting.Size = new System.Drawing.Size(72, 64);
            this.btn_setting.TabIndex = 7;
            this.btn_setting.WaveSize = 0;
            this.btn_setting.Click += new System.EventHandler(this.btn_setting_Click);
            // 
            // FormStart
            // 
            this.AutoHandDpi = false;
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.AutoValidate = System.Windows.Forms.AutoValidate.Disable;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(940, 660);
            this.Controls.Add(this.windowBar);
            this.Controls.Add(this.panel2);
            this.Controls.Add(this.panel4);
            this.Controls.Add(this.panel1);
            this.Dark = true;
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Mode = AntdUI.TAMode.Dark;
            this.Name = "FormStart";
            this.Resizable = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "CMS";
            this.Load += new System.EventHandler(this.FormStart_Load);
            this.panel4.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictOnline)).EndInit();
            this.panel2.ResumeLayout(false);
            this.panel1.ResumeLayout(false);
            this.windowBar.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.pictLogo)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion
        private AntdUI.Panel panel4;
        private System.Windows.Forms.PictureBox pictOnline;
        private AntdUI.Button btnCheckSafe;
        private AntdUI.Alert alertMessage;
        private AntdUI.Button btnCal;
        private AntdUI.Panel panel2;
        private AntdUI.Button btnStart;
        private AntdUI.Button btnStop;
        private AntdUI.Divider divider1;
        private AntdUI.Label lblAmount;
        private AntdUI.Label lblWarn;
        private AntdUI.Divider divider2;
        private AntdUI.Panel panel1;
        private AntdUI.PageHeader windowBar;
        private System.Windows.Forms.PictureBox pictLogo;
        private AntdUI.Button btn_setting;
        private AntdUI.Button btnSwitch;
        private AntdUI.Button btnCheckBack;
        private AntdUI.Divider divider3;
        private AntdUI.Label label1;
        private AntdUI.LabelTime labelTime1;
        private AntdUI.Label label2;
        private AntdUI.Label lblSerialNo;
        private AntdUI.Label lblSoftWare;
        private AntdUI.Label lblTimeout;
        private AntdUI.Label lblSize;
        private AntdUI.Button btnGetVolume;
        private AntdUI.Button btn_help;
        private AntdUI.Label lblVersion;
        private AntdUI.Button btn_lang;
        private System.Windows.Forms.NotifyIcon notifyIcon;
    }
}

