using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Globalization;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    public partial class FormSet : AntdUI.Window
    {
        /// <summary>加载当前配置，并将所有数值限制在控件声明的有效范围内。</summary>
        public FormSet()
        {
            InitializeComponent();
            inputDeviceNo.Text =RunMain.DeviceNo;
            inputRequestUrl.Text = Settings.Default.RequestUrl;
            inputLength.Text = RunMain.CantianerLength+"";
            inputWidth.Text = RunMain.CantianerWidth+"";
            inputHeight.Text = RunMain.CantianerHeight+"";
            SetClampedValue(inputHeightFilter, RunMain.setting.heightFilter);
            SetClampedValue(inputVolSize, RunMain.setting.volSize);
            SetClampedValue(inputOutlierRemovalRadiusSearch, RunMain.setting.outlierRemovalRadiusSearch);
            SetClampedValue(inputROILength, RunMain.setting.checkROILength);
            SetClampedValue(inputROIWidth, RunMain.setting.checkROIWidth);
            SetClampedValue(inputUpper, RunMain.setting.filterHeightUpper);
            SetClampedValue(inputDown, RunMain.setting.filterHeightDown);
            switchRdist.Checked = RunMain.setting.alignedAndOrdered==1;
        }

        /// <summary>安全保存界面配置；无效文本保留此前的有效值。</summary>
        private void FormSet_FormClosed(object sender, FormClosedEventArgs e)
        {
            RunMain.DeviceNo = inputDeviceNo.Text ;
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
            RunMain.setting.heightFilter = ParseFloat(inputHeightFilter.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.heightFilter);
            RunMain.setting.volSize = ParseInt(inputVolSize.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.volSize);
            RunMain.setting.outlierRemovalRadiusSearch = ParseFloat(inputOutlierRemovalRadiusSearch.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.outlierRemovalRadiusSearch);
            RunMain.setting.checkROILength = ParseFloat(inputROILength.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.checkROILength);
            RunMain.setting.checkROIWidth = ParseFloat(inputROIWidth.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.checkROIWidth);
            RunMain.setting.filterHeightUpper = ParseFloat(inputUpper.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.filterHeightUpper);
            RunMain.setting.filterHeightDown = ParseFloat(inputDown.Value.ToString(CultureInfo.InvariantCulture), RunMain.setting.filterHeightDown);
            if (switchRdist.Checked)
                RunMain.setting.alignedAndOrdered = 1;
            else
                RunMain.setting.alignedAndOrdered = 0;
            Settings.Default.RequestUrl = inputRequestUrl.Text;
            Settings.Default.Save();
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

        private void windowBar_BackClick(object sender, EventArgs e)
        {

        }
    }
}
