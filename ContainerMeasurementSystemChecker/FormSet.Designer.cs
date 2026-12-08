namespace ContainerMeasurementSystem
{
    partial class FormSet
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
        private void InitializeComponent()
        {
            this.windowBar = new AntdUI.PageHeader();
            this.collapse1 = new AntdUI.Collapse();
            this.collapseItem1 = new AntdUI.CollapseItem();
            this.inputHeight = new AntdUI.Input();
            this.inputWidth = new AntdUI.Input();
            this.inputLength = new AntdUI.Input();
            this.label1 = new AntdUI.Label();
            this.inputDeviceNo = new AntdUI.Input();
            this.label20 = new AntdUI.Label();
            this.lblServerHint = new AntdUI.Label();
            this.collapseItem2 = new AntdUI.CollapseItem();
            this.switchRdist = new AntdUI.Switch();
            this.label11 = new AntdUI.Label();
            this.labelBottomMargin = new AntdUI.Label();
            this.labelTopMargin = new AntdUI.Label();
            this.inputBottomMargin = new AntdUI.InputNumber();
            this.inputTopMargin = new AntdUI.InputNumber();
            this.labelFrustum = new AntdUI.Label();
            this.inputDown = new AntdUI.InputNumber();
            this.inputUpper = new AntdUI.InputNumber();
            this.label5 = new AntdUI.Label();
            this.inputROIWidth = new AntdUI.InputNumber();
            this.label3 = new AntdUI.Label();
            this.inputROILength = new AntdUI.InputNumber();
            this.inputOutlierRemovalRadiusSearch = new AntdUI.InputNumber();
            this.label2 = new AntdUI.Label();
            this.inputVolSize = new AntdUI.InputNumber();
            this.label4 = new AntdUI.Label();
            this.divider2 = new AntdUI.Divider();
            this.inputHeightFilter = new AntdUI.InputNumber();
            this.label6 = new AntdUI.Label();
            this.inputRequestUrl = new AntdUI.Input();
            this.label7 = new AntdUI.Label();
            this.collapse1.SuspendLayout();
            this.collapseItem1.SuspendLayout();
            this.collapseItem2.SuspendLayout();
            this.SuspendLayout();
            // 
            // windowBar
            // 
            this.windowBar.BackgroundImageLayout = System.Windows.Forms.ImageLayout.Stretch;
            this.windowBar.CloseSize = 60;
            this.windowBar.DividerMargin = 3;
            this.windowBar.DividerShow = true;
            this.windowBar.Dock = System.Windows.Forms.DockStyle.Top;
            this.windowBar.Font = new System.Drawing.Font("幼圆", 15F, System.Drawing.FontStyle.Bold);
            this.windowBar.Location = new System.Drawing.Point(0, 0);
            this.windowBar.MaximizeBox = false;
            this.windowBar.MinimizeBox = false;
            this.windowBar.Name = "windowBar";
            this.windowBar.ShowButton = true;
            this.windowBar.Size = new System.Drawing.Size(940, 52);
            this.windowBar.TabIndex = 36;
            this.windowBar.Text = "常规设置";
            this.windowBar.BackClick += new System.EventHandler(this.windowBar_BackClick);
            // 
            // collapse1
            // 
            this.collapse1.Cursor = System.Windows.Forms.Cursors.Hand;
            this.collapse1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.collapse1.Items.Add(this.collapseItem1);
            this.collapse1.Items.Add(this.collapseItem2);
            this.collapse1.Location = new System.Drawing.Point(0, 52);
            this.collapse1.Name = "collapse1";
            this.collapse1.Size = new System.Drawing.Size(940, 658);
            this.collapse1.TabIndex = 37;
            this.collapse1.Text = "collapse1";
            // 
            // collapseItem1
            // 
            this.collapseItem1.Controls.Add(this.inputRequestUrl);
            this.collapseItem1.Controls.Add(this.lblServerHint);
            this.collapseItem1.Controls.Add(this.label7);
            this.collapseItem1.Controls.Add(this.inputHeight);
            this.collapseItem1.Controls.Add(this.inputWidth);
            this.collapseItem1.Controls.Add(this.inputLength);
            this.collapseItem1.Controls.Add(this.label1);
            this.collapseItem1.Controls.Add(this.inputDeviceNo);
            this.collapseItem1.Controls.Add(this.label20);
            this.collapseItem1.Expand = true;
            this.collapseItem1.Location = new System.Drawing.Point(19, 59);
            this.collapseItem1.Name = "collapseItem1";
            this.collapseItem1.Size = new System.Drawing.Size(902, 153);
            this.collapseItem1.TabIndex = 0;
            this.collapseItem1.Text = "常规设置";
            // 
            // inputHeight
            // 
            this.inputHeight.Location = new System.Drawing.Point(473, 85);
            this.inputHeight.Name = "inputHeight";
            this.inputHeight.Size = new System.Drawing.Size(181, 46);
            this.inputHeight.TabIndex = 52;
            // 
            // inputWidth
            // 
            this.inputWidth.Location = new System.Drawing.Point(286, 85);
            this.inputWidth.Name = "inputWidth";
            this.inputWidth.Size = new System.Drawing.Size(181, 46);
            this.inputWidth.TabIndex = 51;
            // 
            // inputLength
            // 
            this.inputLength.Location = new System.Drawing.Point(99, 85);
            this.inputLength.Name = "inputLength";
            this.inputLength.Size = new System.Drawing.Size(181, 46);
            this.inputLength.TabIndex = 50;
            // 
            // label1
            // 
            this.label1.Location = new System.Drawing.Point(3, 97);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(81, 23);
            this.label1.TabIndex = 49;
            this.label1.Text = "箱规mm";
            this.label1.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // inputDeviceNo
            // 
            this.inputDeviceNo.Location = new System.Drawing.Point(99, 16);
            this.inputDeviceNo.Name = "inputDeviceNo";
            this.inputDeviceNo.Size = new System.Drawing.Size(181, 46);
            this.inputDeviceNo.TabIndex = 48;
            // 
            // label20
            // 
            this.label20.Location = new System.Drawing.Point(3, 29);
            this.label20.Name = "label20";
            this.label20.Size = new System.Drawing.Size(81, 23);
            this.label20.TabIndex = 47;
            this.label20.Text = "工作台";
            this.label20.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblServerHint
            //
            this.lblServerHint.Font = new System.Drawing.Font("Segoe UI", 9F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblServerHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(107)))), ((int)(((byte)(114)))), ((int)(((byte)(128)))));
            this.lblServerHint.Location = new System.Drawing.Point(382, 63);
            this.lblServerHint.Name = "lblServerHint";
            this.lblServerHint.Size = new System.Drawing.Size(517, 18);
            this.lblServerHint.TabIndex = 55;
            this.lblServerHint.Text = "IP:端口，例如 192.168.1.100:8080";
            this.lblServerHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // collapseItem2
            // 
            this.collapseItem2.Controls.Add(this.switchRdist);
            this.collapseItem2.Controls.Add(this.label11);
            this.collapseItem2.Controls.Add(this.labelBottomMargin);
            this.collapseItem2.Controls.Add(this.labelTopMargin);
            this.collapseItem2.Controls.Add(this.inputBottomMargin);
            this.collapseItem2.Controls.Add(this.inputTopMargin);
            this.collapseItem2.Controls.Add(this.labelFrustum);
            this.collapseItem2.Controls.Add(this.inputDown);
            this.collapseItem2.Controls.Add(this.inputUpper);
            this.collapseItem2.Controls.Add(this.label5);
            this.collapseItem2.Controls.Add(this.inputROIWidth);
            this.collapseItem2.Controls.Add(this.label3);
            this.collapseItem2.Controls.Add(this.inputROILength);
            this.collapseItem2.Controls.Add(this.inputOutlierRemovalRadiusSearch);
            this.collapseItem2.Controls.Add(this.label2);
            this.collapseItem2.Controls.Add(this.inputVolSize);
            this.collapseItem2.Controls.Add(this.label4);
            this.collapseItem2.Controls.Add(this.divider2);
            this.collapseItem2.Controls.Add(this.inputHeightFilter);
            this.collapseItem2.Controls.Add(this.label6);
            this.collapseItem2.Expand = true;
            this.collapseItem2.Location = new System.Drawing.Point(19, 284);
            this.collapseItem2.Name = "collapseItem2";
            this.collapseItem2.Size = new System.Drawing.Size(902, 406);
            this.collapseItem2.TabIndex = 1;
            this.collapseItem2.Text = "算法设置";
            // 
            // switchRdist
            // 
            this.switchRdist.Location = new System.Drawing.Point(181, 275);
            this.switchRdist.Name = "switchRdist";
            this.switchRdist.Size = new System.Drawing.Size(99, 42);
            this.switchRdist.TabIndex = 118;
            this.switchRdist.Text = "switch3";
            // 
            // label11
            // 
            this.label11.Font = new System.Drawing.Font("幼圆", 14.25F);
            this.label11.Location = new System.Drawing.Point(1, 285);
            this.label11.Name = "label11";
            this.label11.Size = new System.Drawing.Size(175, 23);
            this.label11.TabIndex = 117;
            this.label11.Text = "深度图对齐";
            this.label11.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // labelBottomMargin
            //
            this.labelBottomMargin.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.labelBottomMargin.Location = new System.Drawing.Point(340, 211);
            this.labelBottomMargin.Name = "labelBottomMargin";
            this.labelBottomMargin.Size = new System.Drawing.Size(140, 18);
            this.labelBottomMargin.TabIndex = 123;
            this.labelBottomMargin.Text = "底边 (mm)";
            this.labelBottomMargin.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            //
            // labelTopMargin
            //
            this.labelTopMargin.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.labelTopMargin.Location = new System.Drawing.Point(181, 211);
            this.labelTopMargin.Name = "labelTopMargin";
            this.labelTopMargin.Size = new System.Drawing.Size(140, 18);
            this.labelTopMargin.TabIndex = 122;
            this.labelTopMargin.Text = "顶边 (mm)";
            this.labelTopMargin.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            //
            // inputBottomMargin
            //
            this.inputBottomMargin.DecimalPlaces = 0;
            this.inputBottomMargin.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputBottomMargin.Location = new System.Drawing.Point(340, 230);
            this.inputBottomMargin.Maximum = new decimal(new int[] {
            250,
            0,
            0,
            0});
            this.inputBottomMargin.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.inputBottomMargin.Name = "inputBottomMargin";
            this.inputBottomMargin.Size = new System.Drawing.Size(140, 34);
            this.inputBottomMargin.TabIndex = 121;
            this.inputBottomMargin.Text = "65";
            this.inputBottomMargin.Value = new decimal(new int[] {
            65,
            0,
            0,
            0});
            //
            // inputTopMargin
            //
            this.inputTopMargin.DecimalPlaces = 0;
            this.inputTopMargin.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputTopMargin.Location = new System.Drawing.Point(181, 230);
            this.inputTopMargin.Maximum = new decimal(new int[] {
            200,
            0,
            0,
            0});
            this.inputTopMargin.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this.inputTopMargin.Name = "inputTopMargin";
            this.inputTopMargin.Size = new System.Drawing.Size(140, 34);
            this.inputTopMargin.TabIndex = 120;
            this.inputTopMargin.Text = "20";
            this.inputTopMargin.Value = new decimal(new int[] {
            20,
            0,
            0,
            0});
            //
            // labelFrustum
            //
            this.labelFrustum.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.labelFrustum.Location = new System.Drawing.Point(1, 230);
            this.labelFrustum.Name = "labelFrustum";
            this.labelFrustum.Size = new System.Drawing.Size(175, 34);
            this.labelFrustum.TabIndex = 119;
            this.labelFrustum.Text = "梯形切边（mm）";
            //
            // inputDown
            // 
            this.inputDown.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputDown.Location = new System.Drawing.Point(340, 174);
            this.inputDown.Maximum = new decimal(new int[] {
            999,
            0,
            0,
            0});
            this.inputDown.Minimum = new decimal(new int[] {
            999,
            0,
            0,
            -2147483648});
            this.inputDown.Name = "inputDown";
            this.inputDown.Size = new System.Drawing.Size(140, 34);
            this.inputDown.TabIndex = 116;
            this.inputDown.Text = "0";
            // 
            // inputUpper
            // 
            this.inputUpper.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputUpper.Location = new System.Drawing.Point(181, 174);
            this.inputUpper.Maximum = new decimal(new int[] {
            999,
            0,
            0,
            0});
            this.inputUpper.Minimum = new decimal(new int[] {
            999,
            0,
            0,
            -2147483648});
            this.inputUpper.Name = "inputUpper";
            this.inputUpper.Size = new System.Drawing.Size(140, 34);
            this.inputUpper.TabIndex = 115;
            this.inputUpper.Text = "0";
            // 
            // label5
            // 
            this.label5.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label5.Location = new System.Drawing.Point(1, 174);
            this.label5.Name = "label5";
            this.label5.Size = new System.Drawing.Size(175, 34);
            this.label5.TabIndex = 114;
            this.label5.Text = "上下采样（mm）";
            // 
            // inputROIWidth
            // 
            this.inputROIWidth.DecimalPlaces = 2;
            this.inputROIWidth.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputROIWidth.Increment = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            this.inputROIWidth.Location = new System.Drawing.Point(340, 138);
            this.inputROIWidth.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.inputROIWidth.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            this.inputROIWidth.Name = "inputROIWidth";
            this.inputROIWidth.Size = new System.Drawing.Size(140, 34);
            this.inputROIWidth.TabIndex = 113;
            this.inputROIWidth.Text = "0.10";
            this.inputROIWidth.Value = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            // 
            // label3
            // 
            this.label3.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label3.Location = new System.Drawing.Point(0, 138);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(175, 34);
            this.label3.TabIndex = 112;
            this.label3.Text = "可用容积（%）";
            // 
            // inputROILength
            // 
            this.inputROILength.DecimalPlaces = 2;
            this.inputROILength.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputROILength.Increment = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            this.inputROILength.Location = new System.Drawing.Point(181, 138);
            this.inputROILength.Maximum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.inputROILength.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            this.inputROILength.Name = "inputROILength";
            this.inputROILength.Size = new System.Drawing.Size(140, 34);
            this.inputROILength.TabIndex = 111;
            this.inputROILength.Text = "0.10";
            this.inputROILength.Value = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            // 
            // inputOutlierRemovalRadiusSearch
            // 
            this.inputOutlierRemovalRadiusSearch.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputOutlierRemovalRadiusSearch.Location = new System.Drawing.Point(181, 102);
            this.inputOutlierRemovalRadiusSearch.Maximum = new decimal(new int[] {
            999,
            0,
            0,
            0});
            this.inputOutlierRemovalRadiusSearch.Minimum = new decimal(new int[] {
            999,
            0,
            0,
            -2147483648});
            this.inputOutlierRemovalRadiusSearch.Name = "inputOutlierRemovalRadiusSearch";
            this.inputOutlierRemovalRadiusSearch.Size = new System.Drawing.Size(140, 34);
            this.inputOutlierRemovalRadiusSearch.TabIndex = 110;
            this.inputOutlierRemovalRadiusSearch.Text = "0";
            // 
            // label2
            // 
            this.label2.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label2.Location = new System.Drawing.Point(0, 102);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(175, 34);
            this.label2.TabIndex = 109;
            this.label2.Text = "半径滤波（mm）";
            // 
            // inputVolSize
            // 
            this.inputVolSize.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputVolSize.Location = new System.Drawing.Point(181, 66);
            this.inputVolSize.Maximum = new decimal(new int[] {
            100,
            0,
            0,
            0});
            this.inputVolSize.Minimum = new decimal(new int[] {
            1,
            0,
            0,
            0});
            this.inputVolSize.Name = "inputVolSize";
            this.inputVolSize.Size = new System.Drawing.Size(140, 34);
            this.inputVolSize.TabIndex = 108;
            this.inputVolSize.Text = "0";
            // 
            // label4
            // 
            this.label4.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label4.Location = new System.Drawing.Point(0, 66);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(175, 34);
            this.label4.TabIndex = 107;
            this.label4.Text = "体素滤波（mm）";
            // 
            // divider2
            // 
            this.divider2.BadgeAlign = AntdUI.TAlignFrom.TL;
            this.divider2.BadgeBack = System.Drawing.SystemColors.ActiveCaptionText;
            this.divider2.BadgeMode = true;
            this.divider2.BadgeOffsetX = 5;
            this.divider2.BadgeOffsetY = 0;
            this.divider2.BadgeSize = 1F;
            this.divider2.BadgeSvg = "";
            this.divider2.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Bold);
            this.divider2.Location = new System.Drawing.Point(3, 3);
            this.divider2.Name = "divider2";
            this.divider2.Orientation = AntdUI.TOrientation.Left;
            this.divider2.Size = new System.Drawing.Size(318, 26);
            this.divider2.TabIndex = 106;
            this.divider2.Text = "参数设置";
            this.divider2.TextPadding = 1.2F;
            this.divider2.Thickness = 4F;
            // 
            // inputHeightFilter
            // 
            this.inputHeightFilter.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.inputHeightFilter.Location = new System.Drawing.Point(181, 30);
            this.inputHeightFilter.Maximum = new decimal(new int[] {
            999,
            0,
            0,
            0});
            this.inputHeightFilter.Minimum = new decimal(new int[] {
            999,
            0,
            0,
            -2147483648});
            this.inputHeightFilter.Name = "inputHeightFilter";
            this.inputHeightFilter.Size = new System.Drawing.Size(140, 34);
            this.inputHeightFilter.TabIndex = 105;
            this.inputHeightFilter.Text = "0";
            // 
            // label6
            // 
            this.label6.Font = new System.Drawing.Font("幼圆", 14.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(134)));
            this.label6.Location = new System.Drawing.Point(0, 30);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(175, 34);
            this.label6.TabIndex = 104;
            this.label6.Text = "过滤高度（mm）";
            // 
            // inputRequestUrl
            // 
            this.inputRequestUrl.Location = new System.Drawing.Point(382, 16);
            this.inputRequestUrl.Name = "inputRequestUrl";
            this.inputRequestUrl.Size = new System.Drawing.Size(517, 46);
            this.inputRequestUrl.TabIndex = 54;
            // 
            // label7
            // 
            this.label7.Location = new System.Drawing.Point(286, 29);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(80, 23);
            this.label7.TabIndex = 53;
            this.label7.Text = "服务器";
            this.label7.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // FormSet
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.White;
            this.ClientSize = new System.Drawing.Size(940, 710);
            this.Controls.Add(this.collapse1);
            this.Controls.Add(this.windowBar);
            this.Name = "FormSet";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "FormSet";
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.FormSet_FormClosed);
            this.collapse1.ResumeLayout(false);
            this.collapseItem1.ResumeLayout(false);
            this.collapseItem2.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private AntdUI.PageHeader windowBar;
        private AntdUI.Collapse collapse1;
        private AntdUI.CollapseItem collapseItem1;
        private AntdUI.CollapseItem collapseItem2;
        private AntdUI.Input inputDeviceNo;
        private AntdUI.Label label20;
        private AntdUI.Label label1;
        private AntdUI.Input inputHeight;
        private AntdUI.Input inputWidth;
        private AntdUI.Input inputLength;
        private AntdUI.InputNumber inputOutlierRemovalRadiusSearch;
        private AntdUI.Label label2;
        private AntdUI.InputNumber inputVolSize;
        private AntdUI.Label label4;
        private AntdUI.Divider divider2;
        private AntdUI.InputNumber inputHeightFilter;
        private AntdUI.Label label6;
        private AntdUI.Label label3;
        private AntdUI.InputNumber inputROILength;
        private AntdUI.InputNumber inputROIWidth;
        private AntdUI.Label label5;
        private AntdUI.InputNumber inputDown;
        private AntdUI.InputNumber inputUpper;
        private AntdUI.Switch switchRdist;
        private AntdUI.Label label11;
        private AntdUI.Label labelFrustum;
        private AntdUI.InputNumber inputTopMargin;
        private AntdUI.InputNumber inputBottomMargin;
        private AntdUI.Label labelTopMargin;
        private AntdUI.Label labelBottomMargin;
        private AntdUI.Input inputRequestUrl;
        private AntdUI.Label label7;
        private AntdUI.Label lblServerHint;
    }
}
