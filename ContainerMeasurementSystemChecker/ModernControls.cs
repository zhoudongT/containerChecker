using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    /// <summary>定义现代状态条使用的语义状态，颜色只表达真实运行结果。</summary>
    public enum ModernStatusKind
    {
        Info,
        Success,
        Warn,
        Error
    }

    /// <summary>提供纯 GDI+ 圆角路径、颜色混合与高清缩放辅助。</summary>
    internal static class ModernControlDrawing
    {
        /// <summary>创建适合当前矩形的圆角路径；调用方负责释放返回对象。</summary>
        public static GraphicsPath CreateRoundedPath(RectangleF bounds, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float safeRadius = Math.Max(0f, Math.Min(radius, Math.Min(bounds.Width, bounds.Height) / 2f));
            float diameter = safeRadius * 2f;
            if (diameter <= 0.5f)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }

            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270f, 90f);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0f, 90f);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        /// <summary>按比例混合两个颜色，比例超出范围时自动夹取。</summary>
        public static Color Blend(Color first, Color second, float secondRatio)
        {
            float ratio = Math.Max(0f, Math.Min(1f, secondRatio));
            int alpha = (int)Math.Round(first.A + (second.A - first.A) * ratio);
            int red = (int)Math.Round(first.R + (second.R - first.R) * ratio);
            int green = (int)Math.Round(first.G + (second.G - first.G) * ratio);
            int blue = (int)Math.Round(first.B + (second.B - first.B) * ratio);
            return Color.FromArgb(alpha, red, green, blue);
        }

        /// <summary>把逻辑像素按控件当前 DPI 转成设备像素。</summary>
        public static float Scale(Graphics graphics, float logicalPixels)
        {
            return logicalPixels * (graphics == null ? 96f : graphics.DpiX) / 96f;
        }

        /// <summary>沿父级控件查找圆角控件外部应显示的实心环绕色。</summary>
        public static Color GetSurroundingColor(Control control)
        {
            Control current = control == null ? null : control.Parent;
            while (current != null)
            {
                if (current is ModernNumericField || current is ModernTextField)
                {
                    return Color.White;
                }

                RoundedCard card = current as RoundedCard;
                if (card != null && card.FillColor.A == 255)
                {
                    return card.FillColor;
                }

                if (current.BackColor != Color.Transparent && current.BackColor.A == 255)
                {
                    return current.BackColor;
                }

                current = current.Parent;
            }

            return SystemColors.Control;
        }
    }

    /// <summary>绘制无阴影、细边框的双缓冲圆角内容卡片。</summary>
    public class RoundedCard : Panel
    {
        private int _cornerRadius = 12;
        private Color _borderColor = Color.FromArgb(226, 232, 240);
        private Color _fillColor = Color.White;
        private float _borderThickness = 1f;

        /// <summary>初始化圆角卡片的双缓冲绘制样式。</summary>
        public RoundedCard()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);
            DoubleBuffered = true;
            BackColor = _fillColor;
        }

        [DefaultValue(12)]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        public Color FillColor
        {
            get { return _fillColor; }
            set
            {
                _fillColor = value;
                BackColor = value;
                Invalidate();
            }
        }

        [DefaultValue(1f)]
        public float BorderThickness
        {
            get { return _borderThickness; }
            set
            {
                _borderThickness = Math.Max(0f, value);
                Invalidate();
            }
        }

        /// <summary>用父表面颜色擦除圆角外部区域，再填充卡片表面。</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color surroundingColor = Parent == null ? SystemColors.Control : Parent.BackColor;
            e.Graphics.Clear(surroundingColor);

            float radius = ModernControlDrawing.Scale(e.Graphics, _cornerRadius);
            RectangleF bounds = new RectangleF(0f, 0f, Math.Max(0f, Width - 1f), Math.Max(0f, Height - 1f));
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(bounds, radius))
            using (SolidBrush brush = new SolidBrush(_fillColor))
            {
                e.Graphics.FillPath(brush, path);
            }
        }

        /// <summary>在卡片边缘绘制抗锯齿细边框。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (_borderThickness <= 0f || Width <= 1 || Height <= 1)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float thickness = ModernControlDrawing.Scale(e.Graphics, _borderThickness);
            float inset = thickness / 2f;
            float radius = ModernControlDrawing.Scale(e.Graphics, _cornerRadius);
            RectangleF bounds = new RectangleF(
                inset,
                inset,
                Math.Max(0f, Width - thickness - 1f),
                Math.Max(0f, Height - thickness - 1f));
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(bounds, radius))
            using (Pen pen = new Pen(_borderColor, thickness))
            {
                e.Graphics.DrawPath(pen, path);
            }
        }
    }

    /// <summary>提供圆角、悬停、按压、禁用和选中状态的触控按钮。</summary>
    public class ModernButton : Button
    {
        private int _cornerRadius = 8;
        private Color _fillColor = Color.White;
        private Color _hoverColor = Color.FromArgb(248, 250, 252);
        private Color _textColor = Color.FromArgb(15, 23, 42);
        private Color _hoverTextColor = Color.FromArgb(15, 23, 42);
        private Color _borderColor = Color.FromArgb(203, 213, 225);
        private Color _activeFillColor = Color.FromArgb(239, 246, 255);
        private Color _activeTextColor = Color.FromArgb(37, 99, 235);
        private Color _activeBorderColor = Color.FromArgb(37, 99, 235);
        private float _activeBorderThickness = 2f;
        private bool _isActive;
        private bool _isHovered;
        private bool _isPressed;

        /// <summary>初始化可由鼠标、触摸和键盘操作的双缓冲按钮。</summary>
        public ModernButton()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);
            DoubleBuffered = true;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Cursor = Cursors.Hand;
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
        }

        [DefaultValue(8)]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        public Color FillColor
        {
            get { return _fillColor; }
            set
            {
                _fillColor = value;
                Invalidate();
            }
        }

        public Color HoverColor
        {
            get { return _hoverColor; }
            set
            {
                _hoverColor = value;
                Invalidate();
            }
        }

        public Color TextColor
        {
            get { return _textColor; }
            set
            {
                _textColor = value;
                ForeColor = value;
                Invalidate();
            }
        }

        public Color HoverTextColor
        {
            get { return _hoverTextColor; }
            set
            {
                _hoverTextColor = value;
                Invalidate();
            }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        public Color ActiveFillColor
        {
            get { return _activeFillColor; }
            set
            {
                _activeFillColor = value;
                Invalidate();
            }
        }

        public Color ActiveTextColor
        {
            get { return _activeTextColor; }
            set
            {
                _activeTextColor = value;
                Invalidate();
            }
        }

        public Color ActiveBorderColor
        {
            get { return _activeBorderColor; }
            set
            {
                _activeBorderColor = value;
                Invalidate();
            }
        }

        public float ActiveBorderThickness
        {
            get { return _activeBorderThickness; }
            set
            {
                _activeBorderThickness = Math.Max(0f, value);
                Invalidate();
            }
        }

        [DefaultValue(false)]
        public bool IsActive
        {
            get { return _isActive; }
            set
            {
                _isActive = value;
                Invalidate();
            }
        }

        /// <summary>记录悬停状态并立即刷新按钮反馈。</summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            base.OnMouseEnter(e);
            Invalidate();
        }

        /// <summary>清除悬停和按压状态，避免指针离开后残留反馈。</summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            base.OnMouseLeave(e);
            Invalidate();
        }

        /// <summary>记录鼠标左键按压状态。</summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _isPressed = true;
            }

            base.OnMouseDown(e);
            Invalidate();
        }

        /// <summary>结束鼠标按压状态。</summary>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            _isPressed = false;
            base.OnMouseUp(e);
            Invalidate();
        }

        /// <summary>避免基类先绘制矩形背景，圆角外部区域统一在 OnPaint 中清除。</summary>
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Background is cleared in OnPaint to avoid double-buffer corner bleed.
        }

        /// <summary>父级变化时重绘按钮，确保圆角外部采用新的环绕色。</summary>
        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            Invalidate();
        }

        /// <summary>背景色变化时重绘按钮，确保圆角外部没有旧颜色残留。</summary>
        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            Invalidate();
        }

        /// <summary>按当前交互状态绘制圆角表面、边框和清晰居中文字。</summary>
        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics graphics = pevent.Graphics;
            graphics.Clear(ModernControlDrawing.GetSurroundingColor(this));
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color fill = _fillColor;
            Color text = _textColor;
            Color border = _borderColor;
            float borderThickness = 1f;
            if (!Enabled)
            {
                fill = Color.FromArgb(241, 245, 249);
                text = Color.FromArgb(148, 163, 184);
                border = Color.FromArgb(226, 232, 240);
            }
            else if (_isPressed)
            {
                fill = ModernControlDrawing.Blend(_hoverColor, Color.Black, 0.08f);
                text = _hoverTextColor;
            }
            else if (_isHovered)
            {
                fill = _hoverColor;
                text = _hoverTextColor;
            }

            if (_isActive && Enabled)
            {
                fill = _activeFillColor;
                text = _activeTextColor;
                border = _activeBorderColor;
                borderThickness = _activeBorderThickness;
            }

            float scaledBorder = ModernControlDrawing.Scale(graphics, borderThickness);
            float inset = scaledBorder / 2f;
            RectangleF bounds = new RectangleF(
                inset,
                inset,
                Math.Max(0f, Width - scaledBorder - 1f),
                Math.Max(0f, Height - scaledBorder - 1f));
            float radius = ModernControlDrawing.Scale(graphics, _cornerRadius);
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(bounds, radius))
            using (SolidBrush fillBrush = new SolidBrush(fill))
            using (Pen borderPen = new Pen(border, scaledBorder))
            {
                graphics.FillPath(fillBrush, path);
                graphics.DrawPath(borderPen, path);
            }

            using (StringFormat format = new StringFormat())
            using (SolidBrush textBrush = new SolidBrush(text))
            {
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;
                graphics.DrawString(Text, Font, textBrush, ClientRectangle, format);
            }

            if (Focused && ShowFocusCues && Enabled)
            {
                Rectangle focusBounds = Rectangle.Inflate(ClientRectangle, -4, -4);
                ControlPaint.DrawFocusRectangle(graphics, focusBounds, text, fill);
            }
        }
    }

    /// <summary>显示 0 到 100 的容积比例，并按阈值改变填充颜色。</summary>
    public class ModernProgressBar : Control
    {
        private float _value;

        /// <summary>初始化无闪烁的圆角比例条。</summary>
        public ModernProgressBar()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint
                | ControlStyles.SupportsTransparentBackColor,
                true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(200, 18);
        }

        [DefaultValue(0f)]
        public float Value
        {
            get { return _value; }
            set
            {
                _value = Math.Max(0f, Math.Min(100f, value));
                Invalidate();
            }
        }

        /// <summary>避免基类先绘制矩形背景，圆角外部区域统一在 OnPaint 中清除。</summary>
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Background is cleared in OnPaint to avoid double-buffer corner bleed.
        }

        /// <summary>绘制 14 像素轨道和按真实比例裁切的彩色填充。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ModernControlDrawing.GetSurroundingColor(this));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float trackHeight = Math.Min(ModernControlDrawing.Scale(e.Graphics, 14f), Height);
            RectangleF trackBounds = new RectangleF(0f, (Height - trackHeight) / 2f, Width, trackHeight);
            using (GraphicsPath trackPath = ModernControlDrawing.CreateRoundedPath(trackBounds, trackHeight / 2f))
            using (SolidBrush trackBrush = new SolidBrush(Color.FromArgb(226, 232, 240)))
            {
                e.Graphics.FillPath(trackBrush, trackPath);
            }

            if (_value <= 0f)
            {
                return;
            }

            Color fillColor = _value < 70f
                ? Color.FromArgb(37, 99, 235)
                : (_value <= 90f ? Color.FromArgb(245, 158, 11) : Color.FromArgb(239, 68, 68));
            float fillWidth = Math.Max(trackHeight, Width * _value / 100f);
            fillWidth = Math.Min(Width, fillWidth);
            RectangleF fillBounds = new RectangleF(trackBounds.X, trackBounds.Y, fillWidth, trackBounds.Height);
            using (GraphicsPath fillPath = ModernControlDrawing.CreateRoundedPath(fillBounds, trackHeight / 2f))
            using (SolidBrush fillBrush = new SolidBrush(fillColor))
            {
                e.Graphics.FillPath(fillBrush, fillPath);
            }
        }
    }

    /// <summary>以圆角表面、语义色状态点和单行文字显示 SDK 状态。</summary>
    public class ModernStatusBanner : Control
    {
        private ModernStatusKind _status = ModernStatusKind.Info;

        /// <summary>初始化双缓冲状态提示条。</summary>
        public ModernStatusBanner()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);
            DoubleBuffered = true;
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
            ForeColor = Color.FromArgb(51, 65, 85);
            Size = new Size(220, 38);
        }

        [DefaultValue(ModernStatusKind.Info)]
        public ModernStatusKind Status
        {
            get { return _status; }
            set
            {
                _status = value;
                Invalidate();
            }
        }

        /// <summary>文字变化时立即刷新状态条。</summary>
        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        /// <summary>避免基类先绘制矩形背景，圆角外部区域统一在 OnPaint 中清除。</summary>
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Background is cleared in OnPaint to avoid double-buffer corner bleed.
        }

        /// <summary>根据语义状态绘制浅色背景、状态点和单行文本。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ModernControlDrawing.GetSurroundingColor(this));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color statusColor;
            Color surfaceColor;
            switch (_status)
            {
                case ModernStatusKind.Success:
                    statusColor = Color.FromArgb(16, 185, 129);
                    surfaceColor = Color.FromArgb(236, 253, 245);
                    break;
                case ModernStatusKind.Warn:
                    statusColor = Color.FromArgb(245, 158, 11);
                    surfaceColor = Color.FromArgb(255, 251, 235);
                    break;
                case ModernStatusKind.Error:
                    statusColor = Color.FromArgb(239, 68, 68);
                    surfaceColor = Color.FromArgb(254, 242, 242);
                    break;
                default:
                    statusColor = Color.FromArgb(59, 130, 246);
                    surfaceColor = Color.FromArgb(239, 246, 255);
                    break;
            }

            RectangleF bounds = new RectangleF(0f, 0f, Math.Max(0f, Width - 1f), Math.Max(0f, Height - 1f));
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(
                bounds,
                ModernControlDrawing.Scale(e.Graphics, 8f)))
            using (SolidBrush surfaceBrush = new SolidBrush(surfaceColor))
            using (Pen borderPen = new Pen(ModernControlDrawing.Blend(surfaceColor, statusColor, 0.25f), 1f))
            {
                e.Graphics.FillPath(surfaceBrush, path);
                e.Graphics.DrawPath(borderPen, path);
            }

            float dotSize = ModernControlDrawing.Scale(e.Graphics, 9f);
            RectangleF dotBounds = new RectangleF(
                ModernControlDrawing.Scale(e.Graphics, 12f),
                (Height - dotSize) / 2f,
                dotSize,
                dotSize);
            using (SolidBrush dotBrush = new SolidBrush(statusColor))
            {
                e.Graphics.FillEllipse(dotBrush, dotBounds);
            }

            RectangleF textBounds = new RectangleF(
                dotBounds.Right + ModernControlDrawing.Scale(e.Graphics, 9f),
                0f,
                Math.Max(0f, Width - dotBounds.Right - ModernControlDrawing.Scale(e.Graphics, 18f)),
                Height);
            using (StringFormat format = new StringFormat())
            using (SolidBrush textBrush = new SolidBrush(ForeColor))
            {
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Center;
                format.Trimming = StringTrimming.EllipsisCharacter;
                format.FormatFlags = StringFormatFlags.NoWrap;
                e.Graphics.DrawString(Text, Font, textBrush, textBounds, format);
            }
        }
    }

    /// <summary>提供带短动画的现代圆角开关，适合触控启停布尔参数。</summary>
    public class ModernToggleSwitch : Control
    {
        private readonly Timer _animationTimer;
        private bool _checked;
        private float _thumbPosition;

        public event EventHandler CheckedChanged;

        /// <summary>初始化可聚焦、可键盘操作的双缓冲开关。</summary>
        public ModernToggleSwitch()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.Selectable
                | ControlStyles.UserPaint,
                true);
            DoubleBuffered = true;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(48, 26);
            _animationTimer = new Timer();
            _animationTimer.Interval = 15;
            _animationTimer.Tick += AnimationTimer_Tick;
        }

        [DefaultValue(false)]
        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value)
                {
                    return;
                }

                _checked = value;
                _animationTimer.Start();
                OnCheckedChanged(EventArgs.Empty);
                Invalidate();
            }
        }

        /// <summary>在控件首次创建时把滑块放到当前布尔状态对应位置。</summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _thumbPosition = _checked ? 1f : 0f;
        }

        /// <summary>单击开关时反转当前状态。</summary>
        protected override void OnClick(EventArgs e)
        {
            if (Enabled)
            {
                Checked = !Checked;
            }

            base.OnClick(e);
        }

        /// <summary>允许空格和回车切换开关，保持无鼠标操作能力。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                Checked = !Checked;
                e.Handled = true;
            }

            base.OnKeyDown(e);
        }

        /// <summary>按固定步长把滑块平滑移动到开或关的位置。</summary>
        private void AnimationTimer_Tick(object sender, EventArgs e)
        {
            float target = _checked ? 1f : 0f;
            float delta = target - _thumbPosition;
            if (Math.Abs(delta) <= 0.08f)
            {
                _thumbPosition = target;
                _animationTimer.Stop();
            }
            else
            {
                _thumbPosition += Math.Sign(delta) * 0.18f;
            }

            Invalidate();
        }

        /// <summary>触发布尔状态变化事件。</summary>
        protected virtual void OnCheckedChanged(EventArgs e)
        {
            EventHandler handler = CheckedChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>避免基类先绘制矩形背景，圆角外部区域统一在 OnPaint 中清除。</summary>
        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            // Background is cleared in OnPaint to avoid double-buffer corner bleed.
        }

        /// <summary>绘制开关轨道、动画滑块和键盘焦点。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ModernControlDrawing.GetSurroundingColor(this));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float inset = ModernControlDrawing.Scale(e.Graphics, 1f);
            RectangleF trackBounds = new RectangleF(inset, inset, Width - inset * 2f, Height - inset * 2f);
            Color trackColor = !Enabled
                ? Color.FromArgb(226, 232, 240)
                : ModernControlDrawing.Blend(
                    Color.FromArgb(203, 213, 225),
                    Color.FromArgb(37, 99, 235),
                    _thumbPosition);
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(trackBounds, trackBounds.Height / 2f))
            using (SolidBrush trackBrush = new SolidBrush(trackColor))
            {
                e.Graphics.FillPath(trackBrush, path);
            }

            float thumbInset = ModernControlDrawing.Scale(e.Graphics, 3f);
            float thumbSize = Math.Max(2f, Height - thumbInset * 2f);
            float travel = Math.Max(0f, Width - thumbInset * 2f - thumbSize);
            RectangleF thumbBounds = new RectangleF(
                thumbInset + travel * _thumbPosition,
                thumbInset,
                thumbSize,
                thumbSize);
            using (SolidBrush thumbBrush = new SolidBrush(Color.White))
            using (Pen thumbPen = new Pen(Color.FromArgb(203, 213, 225), 1f))
            {
                e.Graphics.FillEllipse(thumbBrush, thumbBounds);
                e.Graphics.DrawEllipse(thumbPen, thumbBounds);
            }

            if (Focused && ShowFocusCues)
            {
                ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle);
            }
        }

        /// <summary>释放内部动画计时器，防止窗口关闭后继续回调。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animationTimer.Tick -= AnimationTimer_Tick;
                _animationTimer.Dispose();
            }

            base.Dispose(disposing);
        }
    }

    /// <summary>封装圆角数值输入、触屏键盘入口和紧凑加减按钮。</summary>
    public class ModernNumericField : UserControl
    {
        private readonly TextBox _valueTextBox;
        private readonly ModernButton _minusButton;
        private readonly ModernButton _plusButton;
        private decimal _value;
        private decimal _minimum;
        private decimal _maximum = 100m;
        private decimal _increment = 1m;
        private int _decimalPlaces;
        private Color _borderColor = Color.FromArgb(203, 213, 225);
        private bool _hasFocus;

        public event EventHandler ValueAreaClicked;

        /// <summary>初始化数值文本区及其加减触控按钮。</summary>
        public ModernNumericField()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint
                | ControlStyles.SupportsTransparentBackColor,
                true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(190, 36);
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

            _valueTextBox = new TextBox();
            _valueTextBox.BorderStyle = BorderStyle.None;
            _valueTextBox.TextAlign = HorizontalAlignment.Center;
            _valueTextBox.BackColor = Color.White;
            _valueTextBox.ForeColor = Color.FromArgb(15, 23, 42);
            _valueTextBox.Font = Font;
            _valueTextBox.TabStop = true;
            _valueTextBox.Click += ValueTextBox_Click;
            _valueTextBox.Enter += ValueTextBox_Enter;
            _valueTextBox.Leave += ValueTextBox_Leave;
            _valueTextBox.KeyPress += ValueTextBox_KeyPress;

            _minusButton = CreateStepperButton("−");
            _minusButton.Click += MinusButton_Click;
            _plusButton = CreateStepperButton("+");
            _plusButton.Click += PlusButton_Click;

            Controls.Add(_valueTextBox);
            Controls.Add(_minusButton);
            Controls.Add(_plusButton);
            UpdateTextFromValue();
            LayoutChildren();
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        [DefaultValue(typeof(decimal), "0")]
        public decimal Minimum
        {
            get { return _minimum; }
            set
            {
                _minimum = value;
                if (_maximum < _minimum)
                {
                    _maximum = _minimum;
                }

                Value = _value;
            }
        }

        [DefaultValue(typeof(decimal), "100")]
        public decimal Maximum
        {
            get { return _maximum; }
            set
            {
                _maximum = value;
                if (_minimum > _maximum)
                {
                    _minimum = _maximum;
                }

                Value = _value;
            }
        }

        [DefaultValue(typeof(decimal), "1")]
        public decimal Increment
        {
            get { return _increment; }
            set { _increment = value <= 0m ? 1m : value; }
        }

        [DefaultValue(0)]
        public int DecimalPlaces
        {
            get { return _decimalPlaces; }
            set
            {
                _decimalPlaces = Math.Max(0, Math.Min(6, value));
                UpdateTextFromValue();
            }
        }

        [DefaultValue(typeof(decimal), "0")]
        public decimal Value
        {
            get
            {
                decimal parsedValue;
                if (TryParseValue(_valueTextBox.Text, out parsedValue))
                {
                    _value = Clamp(parsedValue);
                }

                return _value;
            }
            set
            {
                _value = Clamp(value);
                UpdateTextFromValue();
            }
        }

        /// <summary>创建视觉一致的单个步进按钮。</summary>
        private ModernButton CreateStepperButton(string text)
        {
            ModernButton button = new ModernButton();
            button.Text = text;
            button.Font = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);
            button.CornerRadius = 6;
            button.FillColor = Color.FromArgb(248, 250, 252);
            button.HoverColor = Color.FromArgb(239, 246, 255);
            button.BorderColor = Color.FromArgb(226, 232, 240);
            button.TextColor = Color.FromArgb(71, 85, 105);
            button.HoverTextColor = Color.FromArgb(37, 99, 235);
            button.TabStop = false;
            return button;
        }

        /// <summary>数值区被点击时通知宿主打开触屏键盘。</summary>
        private void ValueTextBox_Click(object sender, EventArgs e)
        {
            EventHandler handler = ValueAreaClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>数值文本框获得焦点时切换为蓝色焦点边框。</summary>
        private void ValueTextBox_Enter(object sender, EventArgs e)
        {
            _hasFocus = true;
            Invalidate();
        }

        /// <summary>离开数值文本框时提交有效值，非法文本回退到最近有效值。</summary>
        private void ValueTextBox_Leave(object sender, EventArgs e)
        {
            _hasFocus = false;
            decimal parsedValue;
            if (TryParseValue(_valueTextBox.Text, out parsedValue))
            {
                _value = Clamp(parsedValue);
            }

            UpdateTextFromValue();
            Invalidate();
        }

        /// <summary>限制物理键盘输入为数字、小数点、负号和编辑控制键。</summary>
        private void ValueTextBox_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (char.IsControl(e.KeyChar) || char.IsDigit(e.KeyChar))
            {
                return;
            }

            if (_decimalPlaces > 0 && (e.KeyChar == '.' || e.KeyChar == ','))
            {
                return;
            }

            if (e.KeyChar == '-' && _minimum < 0m && _valueTextBox.SelectionStart == 0)
            {
                return;
            }

            e.Handled = true;
        }

        /// <summary>按单步值减少当前数值并夹取到允许范围。</summary>
        private void MinusButton_Click(object sender, EventArgs e)
        {
            Value = Value - _increment;
        }

        /// <summary>按单步值增加当前数值并夹取到允许范围。</summary>
        private void PlusButton_Click(object sender, EventArgs e)
        {
            Value = Value + _increment;
        }

        /// <summary>窗口缩放后重新排列文本区和右侧加减按钮。</summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
            Invalidate();
        }

        /// <summary>字体变化时同步数值文本框字体。</summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_valueTextBox != null)
            {
                _valueTextBox.Font = Font;
                LayoutChildren();
            }
        }

        /// <summary>计算内部文本区与两个步进按钮的位置。</summary>
        private void LayoutChildren()
        {
            if (_valueTextBox == null)
            {
                return;
            }

            int buttonWidth = Math.Max(24, Math.Min(30, Height - 6));
            int buttonHeight = Math.Max(20, Height - 8);
            int buttonTop = (Height - buttonHeight) / 2;
            _plusButton.SetBounds(Width - buttonWidth - 4, buttonTop, buttonWidth, buttonHeight);
            _minusButton.SetBounds(Width - buttonWidth * 2 - 7, buttonTop, buttonWidth, buttonHeight);
            int textHeight = Math.Min(_valueTextBox.PreferredHeight, Math.Max(18, Height - 8));
            _valueTextBox.SetBounds(
                10,
                (Height - textHeight) / 2,
                Math.Max(24, _minusButton.Left - 16),
                textHeight);
        }

        /// <summary>使用当前区域和不变区域两种格式解析十进制数。</summary>
        private static bool TryParseValue(string text, out decimal value)
        {
            NumberStyles styles = NumberStyles.Number | NumberStyles.AllowLeadingSign;
            return decimal.TryParse(text, styles, CultureInfo.CurrentCulture, out value)
                || decimal.TryParse(text, styles, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>把数值限制在控件声明的最小值和最大值之间。</summary>
        private decimal Clamp(decimal value)
        {
            return Math.Min(_maximum, Math.Max(_minimum, value));
        }

        /// <summary>按声明的小数位数把最近有效值写回文本框。</summary>
        private void UpdateTextFromValue()
        {
            if (_valueTextBox == null)
            {
                return;
            }

            string format = "F" + _decimalPlaces.ToString(CultureInfo.InvariantCulture);
            _valueTextBox.Text = _value.ToString(format, CultureInfo.InvariantCulture);
        }

        /// <summary>避免基类先绘制矩形背景，圆角外部区域统一在 OnPaint 中清除。</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Background is cleared in OnPaint to avoid double-buffer corner bleed.
        }

        /// <summary>绘制白色圆角输入表面及普通或焦点边框。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ModernControlDrawing.GetSurroundingColor(this));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color border = _hasFocus ? Color.FromArgb(37, 99, 235) : _borderColor;
            float thickness = ModernControlDrawing.Scale(e.Graphics, _hasFocus ? 2f : 1f);
            float inset = thickness / 2f;
            RectangleF bounds = new RectangleF(
                inset,
                inset,
                Math.Max(0f, Width - thickness - 1f),
                Math.Max(0f, Height - thickness - 1f));
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(
                bounds,
                ModernControlDrawing.Scale(e.Graphics, 8f)))
            using (SolidBrush fillBrush = new SolidBrush(Color.White))
            using (Pen borderPen = new Pen(border, thickness))
            {
                e.Graphics.FillPath(fillBrush, path);
                e.Graphics.DrawPath(borderPen, path);
            }
        }
    }

    /// <summary>封装带占位文字、圆角边框和触屏键盘入口的普通文本字段。</summary>
    public class ModernTextField : UserControl
    {
        private readonly TextBox _textBox;
        private readonly Label _placeholderLabel;
        private Color _borderColor = Color.FromArgb(203, 213, 225);
        private string _placeholderText = string.Empty;
        private bool _hasFocus;

        public event EventHandler ValueAreaClicked;

        /// <summary>初始化文本框和覆盖式占位标签。</summary>
        public ModernTextField()
        {
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint
                | ControlStyles.SupportsTransparentBackColor,
                true);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(220, 36);
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);

            _textBox = new TextBox();
            _textBox.BorderStyle = BorderStyle.None;
            _textBox.BackColor = Color.White;
            _textBox.ForeColor = Color.FromArgb(15, 23, 42);
            _textBox.Font = Font;
            _textBox.TextChanged += TextBox_TextChanged;
            _textBox.Click += ValueSurface_Click;
            _textBox.Enter += TextBox_Enter;
            _textBox.Leave += TextBox_Leave;

            _placeholderLabel = new Label();
            _placeholderLabel.AutoEllipsis = true;
            _placeholderLabel.BackColor = Color.White;
            _placeholderLabel.ForeColor = Color.FromArgb(148, 163, 184);
            _placeholderLabel.Font = Font;
            _placeholderLabel.TextAlign = ContentAlignment.MiddleLeft;
            _placeholderLabel.Click += PlaceholderLabel_Click;

            Controls.Add(_textBox);
            Controls.Add(_placeholderLabel);
            LayoutChildren();
            UpdatePlaceholderVisibility();
        }

        [Browsable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public override string Text
        {
            get { return _textBox == null ? base.Text : _textBox.Text; }
            set
            {
                string safeValue = value ?? string.Empty;
                if (_textBox == null)
                {
                    base.Text = safeValue;
                    return;
                }

                if (!string.Equals(_textBox.Text, safeValue, StringComparison.Ordinal))
                {
                    _textBox.Text = safeValue;
                }

                UpdatePlaceholderVisibility();
            }
        }

        public string PlaceholderText
        {
            get { return _placeholderText; }
            set
            {
                _placeholderText = value ?? string.Empty;
                if (_placeholderLabel != null)
                {
                    _placeholderLabel.Text = _placeholderText;
                }

                UpdatePlaceholderVisibility();
            }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set
            {
                _borderColor = value;
                Invalidate();
            }
        }

        /// <summary>内部文本变化时同步控件 Text，并更新占位状态。</summary>
        private void TextBox_TextChanged(object sender, EventArgs e)
        {
            base.Text = _textBox.Text;
            UpdatePlaceholderVisibility();
        }

        /// <summary>文本表面被点击时通知宿主打开对应触屏键盘。</summary>
        private void ValueSurface_Click(object sender, EventArgs e)
        {
            OnValueAreaClicked(e);
        }

        /// <summary>占位文字被点击时聚焦文本框并打开触屏键盘。</summary>
        private void PlaceholderLabel_Click(object sender, EventArgs e)
        {
            _textBox.Focus();
            OnValueAreaClicked(e);
        }

        /// <summary>触发文本值区域点击事件。</summary>
        private void OnValueAreaClicked(EventArgs e)
        {
            EventHandler handler = ValueAreaClicked;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>文本框获得焦点时显示蓝色焦点边框。</summary>
        private void TextBox_Enter(object sender, EventArgs e)
        {
            _hasFocus = true;
            UpdatePlaceholderVisibility();
            Invalidate();
        }

        /// <summary>文本框失去焦点时恢复普通边框并按需显示占位文字。</summary>
        private void TextBox_Leave(object sender, EventArgs e)
        {
            _hasFocus = false;
            UpdatePlaceholderVisibility();
            Invalidate();
        }

        /// <summary>窗口缩放后重新排列文本框和占位标签。</summary>
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutChildren();
            Invalidate();
        }

        /// <summary>字体变化时同步内部输入和占位文字字体。</summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            if (_textBox != null)
            {
                _textBox.Font = Font;
                _placeholderLabel.Font = Font;
                LayoutChildren();
            }
        }

        /// <summary>计算文本框和占位标签的内部边距。</summary>
        private void LayoutChildren()
        {
            if (_textBox == null)
            {
                return;
            }

            int horizontalPadding = 12;
            int textHeight = Math.Min(_textBox.PreferredHeight, Math.Max(18, Height - 8));
            Rectangle textBounds = new Rectangle(
                horizontalPadding,
                (Height - textHeight) / 2,
                Math.Max(20, Width - horizontalPadding * 2),
                textHeight);
            _textBox.Bounds = textBounds;
            _placeholderLabel.Bounds = new Rectangle(
                textBounds.X,
                1,
                textBounds.Width,
                Math.Max(1, Height - 2));
        }

        /// <summary>仅在文本为空且没有输入焦点时显示占位文字。</summary>
        private void UpdatePlaceholderVisibility()
        {
            if (_placeholderLabel == null || _textBox == null)
            {
                return;
            }

            _placeholderLabel.Text = _placeholderText;
            _placeholderLabel.Visible = string.IsNullOrEmpty(_textBox.Text) && !_hasFocus;
            if (_placeholderLabel.Visible)
            {
                _placeholderLabel.BringToFront();
            }
        }

        /// <summary>避免基类先绘制矩形背景，圆角外部区域统一在 OnPaint 中清除。</summary>
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Background is cleared in OnPaint to avoid double-buffer corner bleed.
        }

        /// <summary>绘制白色圆角输入表面及普通、错误或焦点边框。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(ModernControlDrawing.GetSurroundingColor(this));
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color border = _hasFocus ? Color.FromArgb(37, 99, 235) : _borderColor;
            float thickness = ModernControlDrawing.Scale(e.Graphics, _hasFocus ? 2f : 1f);
            float inset = thickness / 2f;
            RectangleF bounds = new RectangleF(
                inset,
                inset,
                Math.Max(0f, Width - thickness - 1f),
                Math.Max(0f, Height - thickness - 1f));
            using (GraphicsPath path = ModernControlDrawing.CreateRoundedPath(
                bounds,
                ModernControlDrawing.Scale(e.Graphics, 8f)))
            using (SolidBrush fillBrush = new SolidBrush(Color.White))
            using (Pen borderPen = new Pen(border, thickness))
            {
                e.Graphics.FillPath(fillBrush, path);
                e.Graphics.DrawPath(borderPen, path);
            }
        }
    }
}
