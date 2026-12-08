using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    public partial class FormSet : AntdUI.Window
    {
        public FormSet()
        {
            InitializeComponent();
            inputDeviceNo.Text =RunMain.DeviceNo;
            inputRequestUrl.Text = Settings.Default.RequestUrl;
            inputLength.Text = RunMain.CantianerLength+"";
            inputWidth.Text = RunMain.CantianerWidth+"";
            inputHeight.Text = RunMain.CantianerHeight+"";
            inputHeightFilter.Value = decimal.Parse(RunMain.setting.heightFilter+"");
            inputVolSize.Value = decimal.Parse(RunMain.setting.volSize + "");
            inputOutlierRemovalRadiusSearch.Value = decimal.Parse(RunMain.setting.outlierRemovalRadiusSearch + "");
            inputROILength.Value = decimal.Parse(RunMain.setting.checkROILength + "");
            inputROIWidth.Value = decimal.Parse(RunMain.setting.checkROIWidth + "");
            inputUpper.Value = decimal.Parse(RunMain.setting.filterHeightUpper + "");
            inputDown.Value = decimal.Parse(RunMain.setting.filterHeightDown + "");
            switchRdist.Checked = RunMain.setting.alignedAndOrdered==1;
        }

        private void FormSet_FormClosed(object sender, FormClosedEventArgs e)
        {
            RunMain.DeviceNo = inputDeviceNo.Text ;
            RunMain.CantianerLength = int.Parse(inputLength.Text);
            RunMain.CantianerWidth = int.Parse(inputWidth.Text);
            RunMain.CantianerHeight = int.Parse(inputHeight.Text);
            String filePath = @"./Config/config.ini";
            IniUtility ini = new IniUtility(filePath);
            ini.WriteValue("DeviceInfo", "DeviceNo", RunMain.DeviceNo+"");
            ini.WriteValue("DeviceInfo", "CantianerLength", RunMain.CantianerLength + "");
            ini.WriteValue("DeviceInfo", "CantianerWidth", RunMain.CantianerWidth + "");
            ini.WriteValue("DeviceInfo", "CantianerHeight", RunMain.CantianerHeight + "");

            RunMain.setting.cantainrLength = RunMain.CantianerLength;
            RunMain.setting.cantainrWidth = RunMain.CantianerWidth;

            RunMain.setting.cantainrHeight = RunMain.CantianerHeight;
            RunMain.setting.heightFilter = int.Parse(inputHeightFilter.Value+"");
            RunMain.setting.volSize = int.Parse(inputVolSize.Value + "");
            RunMain.setting.outlierRemovalRadiusSearch = int.Parse(inputOutlierRemovalRadiusSearch.Value + "");
            RunMain.setting.checkROILength = float.Parse(inputROILength.Value + "");
            RunMain.setting.checkROIWidth = float.Parse(inputROIWidth.Value + "");
            RunMain.setting.filterHeightUpper = int.Parse(inputUpper.Value + "");
            RunMain.setting.filterHeightDown = int.Parse(inputDown.Value + "");
            if (switchRdist.Checked)
                RunMain.setting.alignedAndOrdered = 1;
            else
                RunMain.setting.alignedAndOrdered = 0;
            Settings.Default.RequestUrl = inputRequestUrl.Text;
            Settings.Default.Save();
        }

        private void windowBar_BackClick(object sender, EventArgs e)
        {

        }
    }
}
