namespace ContainerMeasurementSystem
{
    partial class FormSet
    {
        private System.ComponentModel.IContainer components = null;

        /// <summary>释放设置窗口设计器创建的托管组件。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>创建现代分区设置窗口的控件树和事件连接。</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.windowBar = new System.Windows.Forms.Panel();
            this.headerBottomBorder = new System.Windows.Forms.Panel();
            this.btnDialogClose = new ContainerMeasurementSystem.ModernButton();
            this.lblSettingsTitle = CreateLabel("lblSettingsTitle", "系统设置", 20, 10, 400, 34, true, 13F);
            this.generalCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblGeneralTitle = CreateLabel("lblGeneralTitle", "设备与通信", 20, 14, 848, 24, true, 10F);
            this.label20 = CreateLabel("label20", "工作台", 20, 49, 96, 34, false, 9F);
            this.inputDeviceNo = CreateTextField("inputDeviceNo", 126, 44, 280, 36);
            this.label7 = CreateLabel("label7", "服务器", 446, 49, 96, 34, false, 9F);
            this.inputRequestUrl = CreateTextField("inputRequestUrl", 552, 44, 316, 36);
            this.lblServerHint = CreateLabel("lblServerHint", "IP:端口，例如 192.168.1.100:8080", 552, 82, 316, 20, false, 8F);
            this.label1 = CreateLabel("label1", "箱规 mm", 20, 119, 96, 34, false, 9F);
            this.lblLength = CreateLabel("lblLength", "长 / L", 126, 119, 50, 34, false, 8.5F);
            this.inputLength = CreateTextField("inputLength", 178, 114, 130, 36);
            this.lblWidth = CreateLabel("lblWidth", "宽 / W", 324, 119, 50, 34, false, 8.5F);
            this.inputWidth = CreateTextField("inputWidth", 376, 114, 130, 36);
            this.lblHeight = CreateLabel("lblHeight", "高 / H", 522, 119, 50, 34, false, 8.5F);
            this.inputHeight = CreateTextField("inputHeight", 574, 114, 130, 36);
            this.algorithmCard = new ContainerMeasurementSystem.RoundedCard();
            this.lblAlgorithmTitle = CreateLabel("lblAlgorithmTitle", "3D 梯形框与点云算法", 20, 14, 848, 24, true, 10F);
            this.frustumPanel = new ContainerMeasurementSystem.RoundedCard();
            this.lblFrustumTitle = CreateLabel("lblFrustumTitle", "3D 梯形切边 (mm)", 14, 7, 806, 22, true, 9F);
            this.labelTopMarginLength = CreateLabel("labelTopMarginLength", "顶面长轴", 16, 33, 140, 34, false, 8.5F);
            this.inputTopMarginLength = CreateNumericField("inputTopMarginLength", 158, 30, 230, 34, 0M, 200M, 0, 1M);
            this.labelTopMarginWidth = CreateLabel("labelTopMarginWidth", "顶面短轴", 420, 33, 140, 34, false, 8.5F);
            this.inputTopMarginWidth = CreateNumericField("inputTopMarginWidth", 562, 30, 230, 34, 0M, 200M, 0, 1M);
            this.labelBottomMarginLength = CreateLabel("labelBottomMarginLength", "底面长轴", 16, 75, 140, 34, false, 8.5F);
            this.inputBottomMarginLength = CreateNumericField("inputBottomMarginLength", 158, 72, 230, 34, 0M, 250M, 0, 1M);
            this.labelBottomMarginWidth = CreateLabel("labelBottomMarginWidth", "底面短轴", 420, 75, 140, 34, false, 8.5F);
            this.inputBottomMarginWidth = CreateNumericField("inputBottomMarginWidth", 562, 72, 230, 34, 0M, 250M, 0, 1M);
            this.label6 = CreateLabel("label6", "过滤高度 (mm)", 20, 176, 162, 34, false, 8.5F);
            this.inputHeightFilter = CreateNumericField("inputHeightFilter", 184, 174, 230, 34, -999M, 999M, 1, 0.1M);
            this.label4 = CreateLabel("label4", "体素滤波 (mm)", 446, 176, 162, 34, false, 8.5F);
            this.inputVolSize = CreateNumericField("inputVolSize", 610, 174, 230, 34, 1M, 100M, 0, 1M);
            this.label2 = CreateLabel("label2", "半径滤波 (mm)", 20, 216, 162, 34, false, 8.5F);
            this.inputOutlierRemovalRadiusSearch = CreateNumericField("inputOutlierRemovalRadiusSearch", 184, 214, 230, 34, -999M, 999M, 1, 0.1M);
            this.label11 = CreateLabel("label11", "深度图对齐", 446, 216, 162, 34, false, 8.5F);
            this.switchRdist = new ContainerMeasurementSystem.ModernToggleSwitch();
            this.label3 = CreateLabel("label3", "可用容积-长 (%)", 20, 256, 162, 34, false, 8.5F);
            this.inputROILength = CreateNumericField("inputROILength", 184, 254, 230, 34, 0.1M, 1M, 2, 0.01M);
            this.lblRoiWidth = CreateLabel("lblRoiWidth", "可用容积-宽 (%)", 446, 256, 162, 34, false, 8.5F);
            this.inputROIWidth = CreateNumericField("inputROIWidth", 610, 254, 230, 34, 0.1M, 1M, 2, 0.01M);
            this.lblUpper = CreateLabel("lblUpper", "上采样 (mm)", 20, 296, 162, 34, false, 8.5F);
            this.inputUpper = CreateNumericField("inputUpper", 184, 294, 230, 34, -999M, 999M, 1, 0.1M);
            this.lblDown = CreateLabel("lblDown", "下采样 (mm)", 446, 296, 162, 34, false, 8.5F);
            this.inputDown = CreateNumericField("inputDown", 610, 294, 230, 34, -999M, 999M, 1, 0.1M);
            this.footerBar = new System.Windows.Forms.Panel();
            this.footerTopBorder = new System.Windows.Forms.Panel();
            this.btnCancel = new ContainerMeasurementSystem.ModernButton();
            this.btnSave = new ContainerMeasurementSystem.ModernButton();
            this.btnResetDefaults = new ContainerMeasurementSystem.ModernButton();
            this.windowBar.SuspendLayout();
            this.generalCard.SuspendLayout();
            this.algorithmCard.SuspendLayout();
            this.frustumPanel.SuspendLayout();
            this.footerBar.SuspendLayout();
            this.SuspendLayout();
            //
            // windowBar
            //
            this.windowBar.BackColor = System.Drawing.Color.White;
            this.windowBar.Controls.Add(this.headerBottomBorder);
            this.windowBar.Controls.Add(this.btnDialogClose);
            this.windowBar.Controls.Add(this.lblSettingsTitle);
            this.windowBar.Location = new System.Drawing.Point(1, 1);
            this.windowBar.Name = "windowBar";
            this.windowBar.Size = new System.Drawing.Size(918, 54);
            this.windowBar.TabIndex = 0;
            this.windowBar.MouseDown += new System.Windows.Forms.MouseEventHandler(this.Header_MouseDown);
            this.windowBar.MouseMove += new System.Windows.Forms.MouseEventHandler(this.Header_MouseMove);
            this.windowBar.MouseUp += new System.Windows.Forms.MouseEventHandler(this.Header_MouseUp);
            //
            // headerBottomBorder
            //
            this.headerBottomBorder.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.headerBottomBorder.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.headerBottomBorder.Location = new System.Drawing.Point(0, 53);
            this.headerBottomBorder.Name = "headerBottomBorder";
            this.headerBottomBorder.Size = new System.Drawing.Size(918, 1);
            this.headerBottomBorder.TabIndex = 2;
            //
            // btnDialogClose
            //
            this.btnDialogClose.BorderColor = System.Drawing.Color.Transparent;
            this.btnDialogClose.CornerRadius = 8;
            this.btnDialogClose.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnDialogClose.FillColor = System.Drawing.Color.White;
            this.btnDialogClose.Font = new System.Drawing.Font("Segoe UI", 14F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnDialogClose.HoverColor = System.Drawing.Color.FromArgb(254, 226, 226);
            this.btnDialogClose.HoverTextColor = System.Drawing.Color.FromArgb(220, 38, 38);
            this.btnDialogClose.Location = new System.Drawing.Point(862, 9);
            this.btnDialogClose.Name = "btnDialogClose";
            this.btnDialogClose.Size = new System.Drawing.Size(40, 36);
            this.btnDialogClose.TabIndex = 1;
            this.btnDialogClose.Text = "×";
            this.btnDialogClose.TextColor = System.Drawing.Color.FromArgb(71, 85, 105);
            this.btnDialogClose.UseVisualStyleBackColor = false;
            this.btnDialogClose.Click += new System.EventHandler(this.btnDialogClose_Click);
            //
            // generalCard
            //
            this.generalCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.generalCard.Controls.Add(this.lblGeneralTitle);
            this.generalCard.Controls.Add(this.label20);
            this.generalCard.Controls.Add(this.inputDeviceNo);
            this.generalCard.Controls.Add(this.label7);
            this.generalCard.Controls.Add(this.inputRequestUrl);
            this.generalCard.Controls.Add(this.lblServerHint);
            this.generalCard.Controls.Add(this.label1);
            this.generalCard.Controls.Add(this.lblLength);
            this.generalCard.Controls.Add(this.inputLength);
            this.generalCard.Controls.Add(this.lblWidth);
            this.generalCard.Controls.Add(this.inputWidth);
            this.generalCard.Controls.Add(this.lblHeight);
            this.generalCard.Controls.Add(this.inputHeight);
            this.generalCard.CornerRadius = 12;
            this.generalCard.FillColor = System.Drawing.Color.White;
            this.generalCard.Location = new System.Drawing.Point(16, 70);
            this.generalCard.Name = "generalCard";
            this.generalCard.Size = new System.Drawing.Size(888, 184);
            this.generalCard.TabIndex = 1;
            //
            // algorithmCard
            //
            this.algorithmCard.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.algorithmCard.Controls.Add(this.lblAlgorithmTitle);
            this.algorithmCard.Controls.Add(this.frustumPanel);
            this.algorithmCard.Controls.Add(this.label6);
            this.algorithmCard.Controls.Add(this.inputHeightFilter);
            this.algorithmCard.Controls.Add(this.label4);
            this.algorithmCard.Controls.Add(this.inputVolSize);
            this.algorithmCard.Controls.Add(this.label2);
            this.algorithmCard.Controls.Add(this.inputOutlierRemovalRadiusSearch);
            this.algorithmCard.Controls.Add(this.label11);
            this.algorithmCard.Controls.Add(this.switchRdist);
            this.algorithmCard.Controls.Add(this.label3);
            this.algorithmCard.Controls.Add(this.inputROILength);
            this.algorithmCard.Controls.Add(this.lblRoiWidth);
            this.algorithmCard.Controls.Add(this.inputROIWidth);
            this.algorithmCard.Controls.Add(this.lblUpper);
            this.algorithmCard.Controls.Add(this.inputUpper);
            this.algorithmCard.Controls.Add(this.lblDown);
            this.algorithmCard.Controls.Add(this.inputDown);
            this.algorithmCard.CornerRadius = 12;
            this.algorithmCard.FillColor = System.Drawing.Color.White;
            this.algorithmCard.Location = new System.Drawing.Point(16, 270);
            this.algorithmCard.Name = "algorithmCard";
            this.algorithmCard.Size = new System.Drawing.Size(888, 341);
            this.algorithmCard.TabIndex = 2;
            //
            // frustumPanel
            //
            this.frustumPanel.BorderColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.frustumPanel.Controls.Add(this.lblFrustumTitle);
            this.frustumPanel.Controls.Add(this.labelTopMarginLength);
            this.frustumPanel.Controls.Add(this.inputTopMarginLength);
            this.frustumPanel.Controls.Add(this.labelTopMarginWidth);
            this.frustumPanel.Controls.Add(this.inputTopMarginWidth);
            this.frustumPanel.Controls.Add(this.labelBottomMarginLength);
            this.frustumPanel.Controls.Add(this.inputBottomMarginLength);
            this.frustumPanel.Controls.Add(this.labelBottomMarginWidth);
            this.frustumPanel.Controls.Add(this.inputBottomMarginWidth);
            this.frustumPanel.CornerRadius = 8;
            this.frustumPanel.FillColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.frustumPanel.Location = new System.Drawing.Point(20, 44);
            this.frustumPanel.Name = "frustumPanel";
            this.frustumPanel.Size = new System.Drawing.Size(848, 118);
            this.frustumPanel.TabIndex = 1;
            //
            // switchRdist
            //
            this.switchRdist.Location = new System.Drawing.Point(610, 220);
            this.switchRdist.Name = "switchRdist";
            this.switchRdist.Size = new System.Drawing.Size(48, 26);
            this.switchRdist.TabIndex = 10;
            //
            // footerBar
            //
            this.footerBar.BackColor = System.Drawing.Color.White;
            this.footerBar.Controls.Add(this.footerTopBorder);
            this.footerBar.Controls.Add(this.btnResetDefaults);
            this.footerBar.Controls.Add(this.btnCancel);
            this.footerBar.Controls.Add(this.btnSave);
            this.footerBar.Location = new System.Drawing.Point(1, 627);
            this.footerBar.Name = "footerBar";
            this.footerBar.Size = new System.Drawing.Size(918, 62);
            this.footerBar.TabIndex = 3;
            //
            // footerTopBorder
            //
            this.footerTopBorder.BackColor = System.Drawing.Color.FromArgb(226, 232, 240);
            this.footerTopBorder.Dock = System.Windows.Forms.DockStyle.Top;
            this.footerTopBorder.Location = new System.Drawing.Point(0, 0);
            this.footerTopBorder.Name = "footerTopBorder";
            this.footerTopBorder.Size = new System.Drawing.Size(918, 1);
            this.footerTopBorder.TabIndex = 2;
            //
            // btnCancel
            //
            this.btnCancel.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            this.btnCancel.CornerRadius = 8;
            this.btnCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnCancel.FillColor = System.Drawing.Color.White;
            this.btnCancel.HoverColor = System.Drawing.Color.FromArgb(248, 250, 252);
            this.btnCancel.HoverTextColor = System.Drawing.Color.FromArgb(15, 23, 42);
            this.btnCancel.Location = new System.Drawing.Point(674, 12);
            this.btnCancel.Name = "btnCancel";
            this.btnCancel.Size = new System.Drawing.Size(96, 38);
            this.btnCancel.TabIndex = 0;
            this.btnCancel.Text = "取消";
            this.btnCancel.TextColor = System.Drawing.Color.FromArgb(51, 65, 85);
            this.btnCancel.UseVisualStyleBackColor = false;
            //
            // btnSave
            //
            this.btnSave.BorderColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnSave.CornerRadius = 8;
            this.btnSave.FillColor = System.Drawing.Color.FromArgb(37, 99, 235);
            this.btnSave.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.btnSave.HoverColor = System.Drawing.Color.FromArgb(29, 78, 216);
            this.btnSave.HoverTextColor = System.Drawing.Color.White;
            this.btnSave.Location = new System.Drawing.Point(782, 12);
            this.btnSave.Name = "btnSave";
            this.btnSave.Size = new System.Drawing.Size(122, 38);
            this.btnSave.TabIndex = 1;
            this.btnSave.Text = "保存并生效";
            this.btnSave.TextColor = System.Drawing.Color.White;
            this.btnSave.UseVisualStyleBackColor = false;
            this.btnSave.Click += new System.EventHandler(this.btnSave_Click);
            //
            // btnResetDefaults
            //
            this.btnResetDefaults.BorderColor = System.Drawing.Color.FromArgb(252, 165, 165);
            this.btnResetDefaults.CornerRadius = 8;
            this.btnResetDefaults.FillColor = System.Drawing.Color.White;
            this.btnResetDefaults.HoverColor = System.Drawing.Color.FromArgb(254, 242, 242);
            this.btnResetDefaults.HoverTextColor = System.Drawing.Color.FromArgb(185, 28, 28);
            this.btnResetDefaults.Location = new System.Drawing.Point(20, 12);
            this.btnResetDefaults.Name = "btnResetDefaults";
            this.btnResetDefaults.Size = new System.Drawing.Size(156, 38);
            this.btnResetDefaults.TabIndex = 2;
            this.btnResetDefaults.Text = "恢复出厂设置";
            this.btnResetDefaults.TextColor = System.Drawing.Color.FromArgb(220, 38, 38);
            this.btnResetDefaults.UseVisualStyleBackColor = false;
            this.btnResetDefaults.Click += new System.EventHandler(this.btnResetDefaults_Click);
            //
            // FormSet
            //
            this.AcceptButton = this.btnSave;
            this.AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            this.BackColor = System.Drawing.Color.FromArgb(241, 245, 249);
            this.CancelButton = this.btnCancel;
            this.ClientSize = new System.Drawing.Size(920, 690);
            this.Controls.Add(this.footerBar);
            this.Controls.Add(this.algorithmCard);
            this.Controls.Add(this.generalCard);
            this.Controls.Add(this.windowBar);
            this.DoubleBuffered = true;
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.Name = "FormSet";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Settings";
            this.windowBar.ResumeLayout(false);
            this.generalCard.ResumeLayout(false);
            this.algorithmCard.ResumeLayout(false);
            this.frustumPanel.ResumeLayout(false);
            this.footerBar.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        /// <summary>创建设置窗口统一排版的标签。</summary>
        private static System.Windows.Forms.Label CreateLabel(
            string name,
            string text,
            int x,
            int y,
            int width,
            int height,
            bool isBold,
            float fontSize)
        {
            System.Windows.Forms.Label label = new System.Windows.Forms.Label();
            label.AutoEllipsis = true;
            label.BackColor = System.Drawing.Color.Transparent;
            label.Font = new System.Drawing.Font(
                "Microsoft YaHei UI",
                fontSize,
                isBold ? System.Drawing.FontStyle.Bold : System.Drawing.FontStyle.Regular,
                System.Drawing.GraphicsUnit.Point,
                ((byte)(134)));
            label.ForeColor = isBold
                ? System.Drawing.Color.FromArgb(15, 23, 42)
                : System.Drawing.Color.FromArgb(71, 85, 105);
            label.Location = new System.Drawing.Point(x, y);
            label.Name = name;
            label.Size = new System.Drawing.Size(width, height);
            label.Text = text;
            label.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            label.UseMnemonic = false;
            return label;
        }

        /// <summary>创建带统一尺寸和边框的现代文本输入。</summary>
        private static ModernTextField CreateTextField(string name, int x, int y, int width, int height)
        {
            ModernTextField field = new ModernTextField();
            field.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            field.Location = new System.Drawing.Point(x, y);
            field.Name = name;
            field.Size = new System.Drawing.Size(width, height);
            return field;
        }

        /// <summary>创建声明范围、精度和步长的现代数值输入。</summary>
        private static ModernNumericField CreateNumericField(
            string name,
            int x,
            int y,
            int width,
            int height,
            decimal minimum,
            decimal maximum,
            int decimalPlaces,
            decimal increment)
        {
            ModernNumericField field = new ModernNumericField();
            field.BorderColor = System.Drawing.Color.FromArgb(203, 213, 225);
            field.DecimalPlaces = decimalPlaces;
            field.Increment = increment;
            field.Location = new System.Drawing.Point(x, y);
            field.Maximum = maximum;
            field.Minimum = minimum;
            field.Name = name;
            field.Size = new System.Drawing.Size(width, height);
            return field;
        }

        #endregion

        private System.Windows.Forms.Panel windowBar;
        private System.Windows.Forms.Panel headerBottomBorder;
        private ModernButton btnDialogClose;
        private System.Windows.Forms.Label lblSettingsTitle;
        private RoundedCard generalCard;
        private System.Windows.Forms.Label lblGeneralTitle;
        private System.Windows.Forms.Label label20;
        private ModernTextField inputDeviceNo;
        private System.Windows.Forms.Label label7;
        private ModernTextField inputRequestUrl;
        private System.Windows.Forms.Label lblServerHint;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.Label lblLength;
        private ModernTextField inputLength;
        private System.Windows.Forms.Label lblWidth;
        private ModernTextField inputWidth;
        private System.Windows.Forms.Label lblHeight;
        private ModernTextField inputHeight;
        private RoundedCard algorithmCard;
        private System.Windows.Forms.Label lblAlgorithmTitle;
        private RoundedCard frustumPanel;
        private System.Windows.Forms.Label lblFrustumTitle;
        private System.Windows.Forms.Label labelTopMarginLength;
        private ModernNumericField inputTopMarginLength;
        private System.Windows.Forms.Label labelTopMarginWidth;
        private ModernNumericField inputTopMarginWidth;
        private System.Windows.Forms.Label labelBottomMarginLength;
        private ModernNumericField inputBottomMarginLength;
        private System.Windows.Forms.Label labelBottomMarginWidth;
        private ModernNumericField inputBottomMarginWidth;
        private System.Windows.Forms.Label label6;
        private ModernNumericField inputHeightFilter;
        private System.Windows.Forms.Label label4;
        private ModernNumericField inputVolSize;
        private System.Windows.Forms.Label label2;
        private ModernNumericField inputOutlierRemovalRadiusSearch;
        private System.Windows.Forms.Label label11;
        private ModernToggleSwitch switchRdist;
        private System.Windows.Forms.Label label3;
        private ModernNumericField inputROILength;
        private System.Windows.Forms.Label lblRoiWidth;
        private ModernNumericField inputROIWidth;
        private System.Windows.Forms.Label lblUpper;
        private ModernNumericField inputUpper;
        private System.Windows.Forms.Label lblDown;
        private ModernNumericField inputDown;
        private System.Windows.Forms.Panel footerBar;
        private System.Windows.Forms.Panel footerTopBorder;
        private ModernButton btnCancel;
        private ModernButton btnSave;
        private ModernButton btnResetDefaults;
    }
}
