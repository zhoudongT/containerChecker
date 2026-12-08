using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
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
            SetClampedValue(inputTopMargin, RunMain.setting.topMargin);
            SetClampedValue(inputBottomMargin, RunMain.setting.bottomMargin);
            switchRdist.Checked = RunMain.setting.alignedAndOrdered == 1;
            WireTouchKeyboards();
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
            RunMain.setting.topMargin = ParseFloat(
                inputTopMargin.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.topMargin);
            RunMain.setting.bottomMargin = ParseFloat(
                inputBottomMargin.Value.ToString(CultureInfo.InvariantCulture),
                RunMain.setting.bottomMargin);
            if (switchRdist.Checked)
            {
                RunMain.setting.alignedAndOrdered = 1;
            }
            else
            {
                RunMain.setting.alignedAndOrdered = 0;
            }

            Settings.Default.RequestUrl = inputRequestUrl.Text;
            Settings.Default.Save();
        }

        /// <summary>为设置页中的全部文本和数值输入连接触屏键盘。</summary>
        private void WireTouchKeyboards()
        {
            WireFullKeyboard(inputDeviceNo, "工作台编号");
            WireFullKeyboard(inputRequestUrl, "服务器地址");
            WireNumericTextKeyboard(inputLength, "箱规-长 (mm)", false, 50M, 3000M);
            WireNumericTextKeyboard(inputWidth, "箱规-宽 (mm)", false, 50M, 3000M);
            WireNumericTextKeyboard(inputHeight, "箱规-高 (mm)", false, 50M, 3000M);
            WireNumericKeyboard(
                inputHeightFilter,
                "过滤高度 (mm)",
                true,
                inputHeightFilter.Minimum,
                inputHeightFilter.Maximum);
            WireNumericKeyboard(inputVolSize, "体素滤波 (mm)", false, 1M, 100M);
            WireNumericKeyboard(
                inputOutlierRemovalRadiusSearch,
                "半径滤波 (mm)",
                true,
                inputOutlierRemovalRadiusSearch.Minimum,
                inputOutlierRemovalRadiusSearch.Maximum);
            WireNumericKeyboard(
                inputROILength,
                "可用容积-长比例",
                true,
                inputROILength.Minimum,
                inputROILength.Maximum);
            WireNumericKeyboard(
                inputROIWidth,
                "可用容积-宽比例",
                true,
                inputROIWidth.Minimum,
                inputROIWidth.Maximum);
            WireNumericKeyboard(
                inputUpper,
                "上采样 (mm)",
                true,
                inputUpper.Minimum,
                inputUpper.Maximum);
            WireNumericKeyboard(
                inputDown,
                "下采样 (mm)",
                true,
                inputDown.Minimum,
                inputDown.Maximum);
            WireNumericKeyboard(inputTopMargin, "梯形顶边切边 (mm)", true, 0M, 200M);
            WireNumericKeyboard(inputBottomMargin, "梯形底边切边 (mm)", true, 0M, 250M);
        }

        /// <summary>为普通文本输入连接完整触屏键盘。</summary>
        private void WireFullKeyboard(AntdUI.Input control, string title)
        {
            control.MouseClick += delegate
            {
                string result;
                if (ShowTouchKeyboard(
                    title,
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

        /// <summary>为存放整数或小数文本的普通输入连接数字触屏键盘。</summary>
        private void WireNumericTextKeyboard(
            AntdUI.Input control,
            string title,
            bool allowDecimal,
            decimal? minimum,
            decimal? maximum)
        {
            control.MouseClick += delegate
            {
                string result;
                if (ShowTouchKeyboard(
                    title,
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
            string title,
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
                    title,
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
