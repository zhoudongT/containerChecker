using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    public partial class FormSet : AntdUI.Window
    {
        private const int InputNumberStepperWidth = 28;
        private bool _keyboardOpening;

        /// <summary>加载当前配置，并将所有数值限制在控件声明的有效范围内。</summary>
        public FormSet()
        {
            InitializeComponent();
            inputDeviceNo.Text = RunMain.DeviceNo;
            inputRequestUrl.Text = Settings.Default.RequestUrl;
            inputLength.Text = RunMain.CantianerLength + "";
            inputWidth.Text = RunMain.CantianerWidth + "";
            inputHeight.Text = RunMain.CantianerHeight + "";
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

        /// <summary>安全保存界面配置；无效文本保留此前的有效值。</summary>
        private void FormSet_FormClosed(object sender, FormClosedEventArgs e)
        {
            RunMain.DeviceNo = inputDeviceNo.Text;
            RunMain.CantianerLength = ParseInt(inputLength.Text, RunMain.CantianerLength);
            RunMain.CantianerWidth = ParseInt(inputWidth.Text, RunMain.CantianerWidth);
            RunMain.CantianerHeight = ParseInt(inputHeight.Text, RunMain.CantianerHeight);
            String filePath = @"./Config/config.ini";
            IniUtility ini = new IniUtility(filePath);
            ini.WriteValue("DeviceInfo", "DeviceNo", RunMain.DeviceNo+"");
            ini.WriteValue("DeviceInfo", "CantianerLength", RunMain.CantianerLength + "");
            ini.WriteValue("DeviceInfo", "CantianerWidth", RunMain.CantianerWidth + "");
            ini.WriteValue("DeviceInfo", "CantianerHeight", RunMain.CantianerHeight + "");

            RunMain.setting.cantainrLength = RunMain.CantianerLength;
            RunMain.setting.cantainrWidth = RunMain.CantianerWidth;

            RunMain.setting.cantainrHeight = RunMain.CantianerHeight;
            RunMain.setting.heightFilter = ParseFloat(
                inputHeightFilter.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.heightFilter);
            RunMain.setting.volSize = ParseInt(inputVolSize.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.volSize);
            RunMain.setting.outlierRemovalRadiusSearch = ParseFloat(
                inputOutlierRemovalRadiusSearch.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.outlierRemovalRadiusSearch);
            RunMain.setting.checkROILength = ParseFloat(
                inputROILength.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.checkROILength);
            RunMain.setting.checkROIWidth = ParseFloat(
                inputROIWidth.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.checkROIWidth);
            RunMain.setting.filterHeightUpper = ParseFloat(
                inputUpper.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.filterHeightUpper);
            RunMain.setting.filterHeightDown = ParseFloat(
                inputDown.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.filterHeightDown);
            RunMain.setting.topMarginLength = ParseFloat(
                inputTopMarginLength.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.topMarginLength);
            RunMain.setting.topMarginWidth = ParseFloat(
                inputTopMarginWidth.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.topMarginWidth);
            RunMain.setting.bottomMarginLength = ParseFloat(
                inputBottomMarginLength.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.bottomMarginLength);
            RunMain.setting.bottomMarginWidth = ParseFloat(
                inputBottomMarginWidth.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.bottomMarginWidth);
            if (switchRdist.Checked)
            {
                RunMain.setting.alignedAndOrdered = 1;
            }
            else
            {
                RunMain.setting.alignedAndOrdered = 0;
            }

            string normalizedRequestUrl;
            if (TouchKeyboardForm.TryValidateIpPort(inputRequestUrl.Text, out normalizedRequestUrl))
            {
                Settings.Default.RequestUrl = normalizedRequestUrl;
            }

            Settings.Default.Save();
        }

        /// <summary>刷新设置页全部控件、服务器占位文字和当前格式提示。</summary>
        private void ApplyLocalization()
        {
            LanguageManager.ApplyLanguage(this);
            inputRequestUrl.PlaceholderText = LanguageManager.GetText("FormSet.ServerPlaceholder");
            UpdateServerHint();
        }

        /// <summary>物理键盘修改服务器地址时立即刷新格式提示状态。</summary>
        private void InputRequestUrl_TextChanged(object sender, EventArgs e)
        {
            UpdateServerHint();
        }

        /// <summary>根据服务器地址合法性显示灰色格式提示或红色纠错提示。</summary>
        private void UpdateServerHint()
        {
            string normalized;
            bool isValid = TouchKeyboardForm.TryValidateIpPort(inputRequestUrl.Text, out normalized);
            lblServerHint.Text = LanguageManager.GetText(
                isValid ? "FormSet.ServerHint" : "FormSet.ServerHintInvalid");
            lblServerHint.ForeColor = isValid
                ? Color.FromArgb(107, 114, 128)
                : Color.FromArgb(220, 38, 38);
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
            WireNumericKeyboard(inputVolSize, "Keyboard.Title.VoxelSize", false, 1M, 100M);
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
            WireNumericKeyboard(inputTopMarginLength, "Keyboard.Title.TopMarginLength", true, 0M, 200M);
            WireNumericKeyboard(inputTopMarginWidth, "Keyboard.Title.TopMarginWidth", true, 0M, 200M);
            WireNumericKeyboard(inputBottomMarginLength, "Keyboard.Title.BottomMarginLength", true, 0M, 250M);
            WireNumericKeyboard(inputBottomMarginWidth, "Keyboard.Title.BottomMarginWidth", true, 0M, 250M);
        }

        /// <summary>为普通文本输入连接完整触屏键盘。</summary>
        private void WireFullKeyboard(AntdUI.Input control, string titleKey)
        {
            control.MouseClick += delegate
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
        private void WireIpPortKeyboard(AntdUI.Input control, string titleKey)
        {
            control.MouseClick += delegate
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
            AntdUI.Input control,
            string titleKey,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum)
        {
            control.MouseClick += delegate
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

        /// <summary>为 AntdUI 数值输入的文本区连接键盘，同时保留右侧步进按钮功能。</summary>
        private void WireNumericKeyboard(
            AntdUI.InputNumber control,
            string titleKey,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum)
        {
            control.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.X >= control.Width - InputNumberStepperWidth)
                {
                    return;
                }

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
                    decimal clampedValue = Math.Min(
                        control.Maximum ?? decimal.MaxValue,
                        Math.Max(control.Minimum ?? decimal.MinValue, value));
                    control.Value = clampedValue;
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

        /// <summary>把配置值夹到数值控件的最小值和最大值之间。</summary>
        private static void SetClampedValue(AntdUI.InputNumber control, float value)
        {
            decimal minimum = control.Minimum ?? decimal.MinValue;
            decimal maximum = control.Maximum ?? decimal.MaxValue;
            decimal decimalValue;
            try
            {
                decimalValue = (decimal)value;
            }
            catch (OverflowException)
            {
                decimalValue = minimum;
            }

            control.Value = Math.Min(maximum, Math.Max(minimum, decimalValue));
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

        /// <summary>按当前区域和不变区域格式解析有限浮点数，失败时返回已有值。</summary>
        private static float ParseFloat(string text, float fallback)
        {
            float value;
            NumberStyles styles = NumberStyles.Float | NumberStyles.AllowThousands;
            if ((float.TryParse(text, styles, CultureInfo.CurrentCulture, out value)
                || float.TryParse(text, styles, CultureInfo.InvariantCulture, out value))
                && !float.IsNaN(value)
                && !float.IsInfinity(value))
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

        /// <summary>处理设置页标题栏返回事件；当前窗口关闭行为由标题栏控件负责。</summary>
        private void windowBar_BackClick(object sender, EventArgs e)
        {
        }
    }
}
