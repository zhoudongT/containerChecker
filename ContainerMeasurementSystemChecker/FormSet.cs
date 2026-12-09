using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    /// <summary>编辑站点、上报服务、箱规和点云算法参数，并仅在确认保存时提交更改。</summary>
    public partial class FormSet : Form
    {
        private bool _keyboardOpening;
        private bool _isDraggingHeader;
        private Point _headerDragOffset;

        /// <summary>指示用户是否确认过恢复出厂 ROI，供主窗体在设置窗体关闭后提交。</summary>
        public bool ResetRoiRequested { get; private set; }

        /// <summary>读取当前有效配置、连接触屏键盘并显示本地化设置界面。</summary>
        public FormSet()
        {
            InitializeComponent();
            inputDeviceNo.Text = RunMain.DeviceNo;
            inputRequestUrl.Text = Settings.Default.RequestUrl;
            inputLength.Text = RunMain.CantianerLength.ToString(CultureInfo.InvariantCulture);
            inputWidth.Text = RunMain.CantianerWidth.ToString(CultureInfo.InvariantCulture);
            inputHeight.Text = RunMain.CantianerHeight.ToString(CultureInfo.InvariantCulture);
            SetClampedValue(inputHeightFilter, RunMain.setting.heightFilter);
            SetClampedValue(inputVolSize, RunMain.setting.volSize);
            SetClampedValue(inputOutlierRemovalRadiusSearch, RunMain.setting.outlierRemovalRadiusSearch);
            SetClampedValue(inputROILength, RunMain.setting.checkROILength);
            SetClampedValue(inputROIWidth, RunMain.setting.checkROIWidth);
            SetClampedValue(inputUpper, RunMain.setting.filterHeightUpper);
            SetClampedValue(inputDown, RunMain.setting.filterHeightDown);
            SetClampedValue(inputTopMarginLength, RunMain.setting.topMarginLength);
            SetClampedValue(inputTopMarginWidth, RunMain.setting.topMarginWidth);
            SetClampedValue(inputBottomMarginLength, RunMain.setting.bottomMarginLength);
            SetClampedValue(inputBottomMarginWidth, RunMain.setting.bottomMarginWidth);
            switchRdist.Checked = RunMain.setting.alignedAndOrdered == 1;
            WireTouchKeyboards();
            inputRequestUrl.TextChanged += InputRequestUrl_TextChanged;
            ApplyLocalization();
        }

        /// <summary>刷新设置页全部静态文本、服务器占位文字和校验提示。</summary>
        private void ApplyLocalization()
        {
            LanguageManager.ApplyLanguage(this);
            inputRequestUrl.PlaceholderText = LanguageManager.GetText("FormSet.ServerPlaceholder");
            UpdateServerHint();
        }

        /// <summary>物理键盘或触屏键盘修改服务器地址时立即刷新校验状态。</summary>
        private void InputRequestUrl_TextChanged(object sender, EventArgs e)
        {
            UpdateServerHint();
        }

        /// <summary>根据服务器地址合法性同步提示文字和输入边框颜色。</summary>
        private void UpdateServerHint()
        {
            string normalized;
            bool isValid = TouchKeyboardForm.TryValidateIpPort(inputRequestUrl.Text, out normalized);
            lblServerHint.Text = LanguageManager.GetText(
                isValid ? "FormSet.ServerHint" : "FormSet.ServerHintInvalid");
            lblServerHint.ForeColor = isValid
                ? Color.FromArgb(100, 116, 139)
                : Color.FromArgb(220, 38, 38);
            inputRequestUrl.BorderColor = isValid
                ? Color.FromArgb(203, 213, 225)
                : Color.FromArgb(239, 68, 68);
        }

        /// <summary>为设置页中的全部文本和数值输入连接触屏键盘。</summary>
        private void WireTouchKeyboards()
        {
            WireFullKeyboard(inputDeviceNo, "Keyboard.Title.DeviceNo");
            WireIpPortKeyboard(inputRequestUrl, "Keyboard.Title.Server");
            WireNumericTextKeyboard(inputLength, "Keyboard.Title.BoxLength", false, 50M, 3000M);
            WireNumericTextKeyboard(inputWidth, "Keyboard.Title.BoxWidth", false, 50M, 3000M);
            WireNumericTextKeyboard(inputHeight, "Keyboard.Title.BoxHeight", false, 50M, 3000M);
            WireNumericKeyboard(
                inputHeightFilter,
                "Keyboard.Title.HeightFilter",
                true,
                inputHeightFilter.Minimum,
                inputHeightFilter.Maximum);
            WireNumericKeyboard(
                inputVolSize,
                "Keyboard.Title.VoxelSize",
                false,
                inputVolSize.Minimum,
                inputVolSize.Maximum);
            WireNumericKeyboard(
                inputOutlierRemovalRadiusSearch,
                "Keyboard.Title.RadiusFilter",
                true,
                inputOutlierRemovalRadiusSearch.Minimum,
                inputOutlierRemovalRadiusSearch.Maximum);
            WireNumericKeyboard(
                inputROILength,
                "Keyboard.Title.RoiLength",
                true,
                inputROILength.Minimum,
                inputROILength.Maximum);
            WireNumericKeyboard(
                inputROIWidth,
                "Keyboard.Title.RoiWidth",
                true,
                inputROIWidth.Minimum,
                inputROIWidth.Maximum);
            WireNumericKeyboard(
                inputUpper,
                "Keyboard.Title.UpperBand",
                true,
                inputUpper.Minimum,
                inputUpper.Maximum);
            WireNumericKeyboard(
                inputDown,
                "Keyboard.Title.LowerBand",
                true,
                inputDown.Minimum,
                inputDown.Maximum);
            WireNumericKeyboard(
                inputTopMarginLength,
                "Keyboard.Title.TopMarginLength",
                true,
                inputTopMarginLength.Minimum,
                inputTopMarginLength.Maximum);
            WireNumericKeyboard(
                inputTopMarginWidth,
                "Keyboard.Title.TopMarginWidth",
                true,
                inputTopMarginWidth.Minimum,
                inputTopMarginWidth.Maximum);
            WireNumericKeyboard(
                inputBottomMarginLength,
                "Keyboard.Title.BottomMarginLength",
                true,
                inputBottomMarginLength.Minimum,
                inputBottomMarginLength.Maximum);
            WireNumericKeyboard(
                inputBottomMarginWidth,
                "Keyboard.Title.BottomMarginWidth",
                true,
                inputBottomMarginWidth.Minimum,
                inputBottomMarginWidth.Maximum);
        }

        /// <summary>为普通文本输入连接完整触屏键盘。</summary>
        private void WireFullKeyboard(ModernTextField control, string titleKey)
        {
            control.ValueAreaClicked += delegate
            {
                string result;
                if (ShowTouchKeyboard(
                    LanguageManager.GetText(titleKey),
                    control.Text,
                    TouchKeyboardMode.Full,
                    false,
                    null,
                    null,
                    out result))
                {
                    control.Text = result;
                }
            };
        }

        /// <summary>为服务器输入连接专用 IPv4:Port 触屏键盘。</summary>
        private void WireIpPortKeyboard(ModernTextField control, string titleKey)
        {
            control.ValueAreaClicked += delegate
            {
                string result;
                if (ShowTouchKeyboard(
                    LanguageManager.GetText(titleKey),
                    control.Text,
                    TouchKeyboardMode.IpPort,
                    false,
                    null,
                    null,
                    out result))
                {
                    control.Text = result;
                }
            };
        }

        /// <summary>为存放整数或小数文本的普通输入连接数字触屏键盘。</summary>
        private void WireNumericTextKeyboard(
            ModernTextField control,
            string titleKey,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum)
        {
            control.ValueAreaClicked += delegate
            {
                string result;
                if (ShowTouchKeyboard(
                    LanguageManager.GetText(titleKey),
                    control.Text,
                    TouchKeyboardMode.Numeric,
                    allowDecimal,
                    minimum,
                    maximum,
                    out result))
                {
                    control.Text = result;
                }
            };
        }

        /// <summary>为现代数值字段连接键盘入口，同时保留字段内部加减按钮。</summary>
        private void WireNumericKeyboard(
            ModernNumericField control,
            string titleKey,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum)
        {
            control.ValueAreaClicked += delegate
            {
                string result;
                if (!ShowTouchKeyboard(
                    LanguageManager.GetText(titleKey),
                    control.Value.ToString(CultureInfo.InvariantCulture),
                    TouchKeyboardMode.Numeric,
                    allowDecimal,
                    minimum,
                    maximum,
                    out result))
                {
                    return;
                }

                decimal value;
                if (TryParseDecimal(result, out value))
                {
                    control.Value = value;
                }
            };
        }

        /// <summary>在防重入保护下显示触屏键盘，关闭键盘后恢复可再次打开状态。</summary>
        private bool ShowTouchKeyboard(
            string title,
            string initialValue,
            TouchKeyboardMode mode,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum,
            out string result)
        {
            result = null;
            if (_keyboardOpening)
            {
                return false;
            }

            _keyboardOpening = true;
            try
            {
                return TouchKeyboardForm.ShowKeyboard(
                    this,
                    title,
                    initialValue,
                    mode,
                    allowDecimal,
                    minimum,
                    maximum,
                    out result);
            }
            finally
            {
                _keyboardOpening = false;
            }
        }

        /// <summary>把配置值夹到现代数值控件声明的范围内。</summary>
        private static void SetClampedValue(ModernNumericField control, float value)
        {
            decimal decimalValue;
            try
            {
                decimalValue = (decimal)value;
            }
            catch (OverflowException)
            {
                decimalValue = control.Minimum;
            }

            control.Value = Math.Min(control.Maximum, Math.Max(control.Minimum, decimalValue));
        }

        /// <summary>按当前区域和不变区域格式解析整数，失败时返回已有值。</summary>
        private static int ParseInt(string text, int fallback)
        {
            int value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value)
                || int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            return fallback;
        }

        /// <summary>按当前区域和不变区域格式解析 decimal，供触屏键盘结果赋值使用。</summary>
        private static bool TryParseDecimal(string text, out decimal value)
        {
            NumberStyles styles = NumberStyles.Number | NumberStyles.AllowLeadingSign;
            return decimal.TryParse(text, styles, CultureInfo.CurrentCulture, out value)
                || decimal.TryParse(text, styles, CultureInfo.InvariantCulture, out value);
        }

        /// <summary>校验服务器地址并把当前全部设置写入运行状态、INI 和用户配置。</summary>
        private void btnSave_Click(object sender, EventArgs e)
        {
            string normalizedRequestUrl;
            if (!TouchKeyboardForm.TryValidateIpPort(inputRequestUrl.Text, out normalizedRequestUrl))
            {
                UpdateServerHint();
                return;
            }

            if (ResetRoiRequested)
            {
                Setting defaults = SieansVolumeSDK.CreateFactoryDefaultSetting();
                RunMain.setting.backDistanceThreshold = defaults.backDistanceThreshold;
                RunMain.setting.backMaxIterations = defaults.backMaxIterations;
                RunMain.setting.heightAlarmCount = defaults.heightAlarmCount;
                RunMain.setting.outlierRemovalMinNeighborsInRadius =
                    defaults.outlierRemovalMinNeighborsInRadius;
                RunMain.setting.fixLength = defaults.fixLength;
                RunMain.setting.fixWidth = defaults.fixWidth;
            }

            SaveConfiguration(normalizedRequestUrl);
            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>确认后把可编辑参数预填为出厂值，并保留站点与服务器配置。</summary>
        private void btnResetDefaults_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                this,
                LanguageManager.GetText("FormSet.ResetConfirm.Message"),
                LanguageManager.GetText("FormSet.ResetConfirm.Title"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result != DialogResult.Yes)
            {
                return;
            }

            Setting defaults = SieansVolumeSDK.CreateFactoryDefaultSetting();
            inputLength.Text = defaults.cantainrLength.ToString(CultureInfo.InvariantCulture);
            inputWidth.Text = defaults.cantainrWidth.ToString(CultureInfo.InvariantCulture);
            inputHeight.Text = defaults.cantainrHeight.ToString(CultureInfo.InvariantCulture);
            SetClampedValue(inputTopMarginLength, defaults.topMarginLength);
            SetClampedValue(inputTopMarginWidth, defaults.topMarginWidth);
            SetClampedValue(inputBottomMarginLength, defaults.bottomMarginLength);
            SetClampedValue(inputBottomMarginWidth, defaults.bottomMarginWidth);
            SetClampedValue(inputHeightFilter, defaults.heightFilter);
            SetClampedValue(inputVolSize, defaults.volSize);
            SetClampedValue(inputOutlierRemovalRadiusSearch, defaults.outlierRemovalRadiusSearch);
            SetClampedValue(inputROILength, defaults.checkROILength);
            SetClampedValue(inputROIWidth, defaults.checkROIWidth);
            SetClampedValue(inputUpper, defaults.filterHeightUpper);
            SetClampedValue(inputDown, defaults.filterHeightDown);
            switchRdist.Checked = false;

            if (string.IsNullOrWhiteSpace(inputDeviceNo.Text))
            {
                inputDeviceNo.Text = "101";
            }

            ResetRoiRequested = true;
        }

        /// <summary>以一次确认操作提交站点、箱规、算法与服务器配置。</summary>
        private void SaveConfiguration(string normalizedRequestUrl)
        {
            RunMain.DeviceNo = inputDeviceNo.Text;
            RunMain.CantianerLength = ParseInt(inputLength.Text, RunMain.CantianerLength);
            RunMain.CantianerWidth = ParseInt(inputWidth.Text, RunMain.CantianerWidth);
            RunMain.CantianerHeight = ParseInt(inputHeight.Text, RunMain.CantianerHeight);

            const string filePath = @"./Config/config.ini";
            IniUtility ini = new IniUtility(filePath);
            ini.WriteValue("DeviceInfo", "DeviceNo", RunMain.DeviceNo);
            ini.WriteValue("DeviceInfo", "CantianerLength", RunMain.CantianerLength.ToString(CultureInfo.InvariantCulture));
            ini.WriteValue("DeviceInfo", "CantianerWidth", RunMain.CantianerWidth.ToString(CultureInfo.InvariantCulture));
            ini.WriteValue("DeviceInfo", "CantianerHeight", RunMain.CantianerHeight.ToString(CultureInfo.InvariantCulture));

            RunMain.setting.cantainrLength = RunMain.CantianerLength;
            RunMain.setting.cantainrWidth = RunMain.CantianerWidth;
            RunMain.setting.cantainrHeight = RunMain.CantianerHeight;
            RunMain.setting.heightFilter = (float)inputHeightFilter.Value;
            RunMain.setting.volSize = decimal.ToInt32(inputVolSize.Value);
            RunMain.setting.outlierRemovalRadiusSearch = (float)inputOutlierRemovalRadiusSearch.Value;
            RunMain.setting.checkROILength = (float)inputROILength.Value;
            RunMain.setting.checkROIWidth = (float)inputROIWidth.Value;
            RunMain.setting.filterHeightUpper = (float)inputUpper.Value;
            RunMain.setting.filterHeightDown = (float)inputDown.Value;
            RunMain.setting.topMarginLength = (float)inputTopMarginLength.Value;
            RunMain.setting.topMarginWidth = (float)inputTopMarginWidth.Value;
            RunMain.setting.bottomMarginLength = (float)inputBottomMarginLength.Value;
            RunMain.setting.bottomMarginWidth = (float)inputBottomMarginWidth.Value;
            RunMain.setting.alignedAndOrdered = switchRdist.Checked ? 1 : 0;

            Settings.Default.RequestUrl = normalizedRequestUrl;
            Settings.Default.Save();
        }

        /// <summary>关闭按钮始终按取消处理，不提交当前编辑值。</summary>
        private void btnDialogClose_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        /// <summary>按下标题栏时记录无边框窗口拖拽起点。</summary>
        private void Header_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            _isDraggingHeader = true;
            _headerDragOffset = new Point(e.X, e.Y);
        }

        /// <summary>拖动标题栏时移动设置窗口。</summary>
        private void Header_MouseMove(object sender, MouseEventArgs e)
        {
            if (!_isDraggingHeader || e.Button != MouseButtons.Left)
            {
                return;
            }

            Point cursor = Control.MousePosition;
            Location = new Point(cursor.X - _headerDragOffset.X, cursor.Y - _headerDragOffset.Y);
        }

        /// <summary>松开鼠标时结束标题栏拖拽。</summary>
        private void Header_MouseUp(object sender, MouseEventArgs e)
        {
            _isDraggingHeader = false;
        }

        /// <summary>在无边框窗口外沿绘制一像素冷灰边框。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Color.FromArgb(203, 213, 225), 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            }
        }
    }
}
