using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    public partial class FormStart : AntdUI.Window
    {
        private enum WarnState
        {
            None,
            Normal,
            OverHeight
        }

        bool dispDepthType = true;
        SieansVolumeSDK sieansVolumeSDK;

        private WarnState _lastWarnState = WarnState.Normal;

        private const int VolumeWindowSize = 5;
        private const float VolumeEmaAlpha = 0.35f;
        private const float VolumeEmaRetention = 0.65f;
        private const float VolumeJumpThreshold = 8.0f;
        private const float VolumeDisplayDeadband = 0.5f;
        private readonly Queue<float> _volumeWindow = new Queue<float>();
        private bool _hasStableVolume;
        private float _emaVolume;
        private float _displayedVolume;

        /// <summary>加载已保存语言，初始化界面和 SDK，并应用当前语言文本。</summary>
        public FormStart()
        {
            LanguageManager.LoadSavedLanguage();
            InitializeComponent();
            ApplyLocalization();
            sieansVolumeSDK = new SieansVolumeSDK();

            btnCheckSafe.Enabled = !dispDepthType;
            btnCheckBack.Enabled = !dispDepthType;
            btnCal.Enabled = !dispDepthType;
            btnGetVolume.Enabled = !dispDepthType;
            sieansVolumeSDK.DataInterpreted += new SieansVolumeSDK.DataInterpretHandler(ThreadDataInterpreted);
            sieansVolumeSDK.StateReceived += new SieansVolumeSDK.StateReceiveHandler(ThreadStateReceived);

            initConfig();
        }

        /// <summary>刷新主窗口全部静态文本、语言切换按钮和动态警告状态。</summary>
        private void ApplyLocalization()
        {
            bool showsDefaultAlert = alertMessage.Text == "暂无警告"
                || alertMessage.Text == "No warnings";
            LanguageManager.ApplyLanguage(this);
            btn_lang.Text = LanguageManager.GetText("Language.Toggle");
            ApplyWarnStateText();

            if (showsDefaultAlert)
            {
                alertMessage.Text = LanguageManager.GetText("Status.NoWarnings");
            }
        }

        /// <summary>切换中英文并立即刷新当前主窗口。</summary>
        private void btn_lang_Click(object sender, EventArgs e)
        {
            LanguageManager.ToggleLanguage();
            ApplyLocalization();
        }

        /// <summary>记录并显示测量警告状态，使语言切换后可重新生成对应文本。</summary>
        private void SetWarnState(WarnState state)
        {
            _lastWarnState = state;
            ApplyWarnStateText();
        }

        /// <summary>按当前语言显示最后一次警告状态，并同步状态颜色。</summary>
        private void ApplyWarnStateText()
        {
            if (_lastWarnState == WarnState.OverHeight)
            {
                lblWarn.Text = LanguageManager.GetText("Warning.OverHeight");
                lblWarn.ForeColor = Color.Red;
            }
            else if (_lastWarnState == WarnState.Normal)
            {
                lblWarn.Text = LanguageManager.GetText("Warning.Normal");
                lblWarn.ForeColor = Color.Green;
            }
            else
            {
                lblWarn.Text = LanguageManager.GetText("Warning.None");
                lblWarn.ForeColor = Color.Gray;
            }
        }

        private void initConfig()
        {
            RunMain.setting = sieansVolumeSDK.setting;
            String filePath = @"./Config/config.ini";
            IniUtility ini = new IniUtility(filePath);
            // 写入值
            if (File.Exists(filePath))
            {
                try
                {
                    RunMain.DeviceNo = ini.ReadValue("DeviceInfo", "DeviceNo");
                    if (string.IsNullOrEmpty(RunMain.DeviceNo))
                        RunMain.DeviceNo = "101";

                    if (int.TryParse(ini.ReadValue("DeviceInfo", "CantianerLength"), out int length))
                        RunMain.CantianerLength = length;
                    else
                        RunMain.CantianerLength = 600;

                    if (int.TryParse(ini.ReadValue("DeviceInfo", "CantianerWidth"), out int width))
                        RunMain.CantianerWidth = width;
                    else
                        RunMain.CantianerWidth = 395;

                    if (int.TryParse(ini.ReadValue("DeviceInfo", "CantianerHeight"), out int height))
                        RunMain.CantianerHeight = height;
                    else
                        RunMain.CantianerHeight = 270;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"读取配置文件失败: {ex}");
                    // 使用默认值
                    RunMain.DeviceNo = "101";
                    RunMain.CantianerLength = 600;
                    RunMain.CantianerWidth = 395;
                    RunMain.CantianerHeight = 270;
                }
            } else {

                RunMain.DeviceNo = "101";
                ini.WriteValue("DeviceInfo", "DeviceNo","101");
                RunMain.CantianerLength = 600;
                ini.WriteValue("DeviceInfo", "CantianerLength", "600");
                //底部滤波
                RunMain.CantianerWidth = 395;
                ini.WriteValue("DeviceInfo", "CantianerWidth", "395");
                RunMain.CantianerHeight = 270;
                ini.WriteValue("DeviceInfo", "CantianerHeight", "270");
            }
        }

        /// <summary>把 SDK 连接状态切回 UI 线程并更新按钮状态。</summary>
        private void ThreadStateReceived(bool connected, object objValue)
        {
            if (!this.IsHandleCreated || this.IsDisposed || this.Disposing)
            {
                return;
            }

            if (this.InvokeRequired)
            {
                try
                {
                    Action<bool, object> dlgt = ThreadStateReceived;
                    this.BeginInvoke(dlgt, new object[] { connected, objValue });
                }
                catch (InvalidOperationException)
                {
                    return;
                }
                return;
            }

            if (connected)
            {
                alertMessage.Icon = AntdUI.TType.Success;
                btnStart.Enabled = false;
                btnStop.Enabled = true;
            }
        }
        String messageCode = "";
        ResultVolume volune = new ResultVolume();

        /// <summary>把 SDK 数据切回 UI 线程，并接管或释放回调传入的 Bitmap。</summary>
        private void ThreadDataInterpreted(int type, object objData)
        {
            if (!this.IsHandleCreated || this.IsDisposed || this.Disposing)
            {
                DisposeImageData(type, objData);
                return;
            }

            if (this.InvokeRequired)
            {
                try
                {
                    Action<int, object> dlgt = ThreadDataInterpreted;
                    this.BeginInvoke(dlgt, new object[] { type, objData });
                }
                catch (InvalidOperationException)
                {
                    DisposeImageData(type, objData);
                }
                return;
            }

            try
            {
                            if (type > 99)
                            {
                                if (type == 300)
                                {
                                    lblSoftWare.Text = objData.ToString();
                                }
                                else if (type == 301)
                                {
                                    lblSerialNo.Text = objData.ToString();
                                }
                                else if (type == 400)
                                {
                                    ResetVolumeStabilizer();
                                    if (volune == null)
                                        volune = new ResultVolume();
                                    volune.volume = 0;
                                    volune.length = 0;
                                    volune.width = 0;
                                    volune.height = 0;
                                    alertMessage.Icon = AntdUI.TType.Warn;
                                    //messageCode = objData.ToString();
                                    //uploadmeasure(messageCode, "100");
                                    if (objData.ToString().IndexOf("CANTAINER") >= 0)
                                    {
                                        uploadmeasure("EMPTY_DATA", "100");
                                    }
                                    else
                                    {
                                        messageCode = objData.ToString();
                                        uploadmeasure(messageCode, "100");
                                    }
                                }
                                else
                                {
                                    alertMessage.Text = objData.ToString();
                                    if (objData.ToString().IndexOf("ERROR") >= 0)
                                    {
                                        ResetVolumeStabilizer();
                                        alertMessage.Icon = AntdUI.TType.Error;
                                        if (volune == null)
                                            volune = new ResultVolume();
                                        volune.volume = 0;
                                        volune.length = 0;
                                        volune.width = 0;
                                        volune.height = 0;
                                        uploadmeasure("CAMERA_ERROR", "100");

                                    }
                                    else
                                    {
                                        alertMessage.Icon = AntdUI.TType.Success;
                                    }
                                }
                            }
                            else if (type == 0)
                            {

                                ResultVolume containerInfo = objData as ResultVolume;
                                volune = containerInfo;
                                messageCode = "";
                                if (containerInfo != null)
                                {
                                    lblTimeout.Text = Math.Round(containerInfo.timeout, 0) + " ms";

                                    float length = (containerInfo.length > containerInfo.width) ? containerInfo.length : containerInfo.width;
                                    float width = (containerInfo.length > containerInfo.width) ? containerInfo.width : containerInfo.length;

                                    if (Math.Abs(RunMain.CantianerLength - length) >= 8 || Math.Abs(RunMain.CantianerWidth - width) >= 8)
                                    {
                                        alertMessage.Icon = AntdUI.TType.Error;
                                        SetWarnState(WarnState.OverHeight);
                                        lblSize.Text = Math.Round(containerInfo.length, 0) + " x " + Math.Round(containerInfo.width, 0);
                                        lblAmount.Text = "0 %";
                                        volune.volume = 0;
                                        ResetVolumeStabilizer();
                                        uploadmeasure("OVER_HEIGHT", "0");
                                    }
                                    else
                                    {


                                        if (containerInfo.highFlag)
                                        {
                                            SetWarnState(WarnState.OverHeight);
                                            messageCode = "OVER_HEIGHT";

                                        }
                                        else
                                        {
                                            SetWarnState(WarnState.Normal);
                                        }
                                        lblSize.Text = Math.Round(containerInfo.length, 0) + " x " + Math.Round(containerInfo.width, 0);
                                        float stableVolume = StabilizeVolume(containerInfo.volume);
                                        lblAmount.Text = Math.Round(stableVolume, 1) + " %";
                                        uploadmeasure(
                                            messageCode,
                                            Math.Round(stableVolume, 1).ToString(CultureInfo.InvariantCulture));
                                    }
                                }
                            }
                            else
                            {
                                Bitmap bitmap = objData as Bitmap;
                                if (bitmap != null)
                                {
                                    bool shouldDisplay = (dispDepthType && type == 1)
                                        || (!dispDepthType && type == 2);
                                    if (!shouldDisplay)
                                    {
                                        bitmap.Dispose();
                                        return;
                                    }

                                    try
                                    {
                                        Image oldImage = pictOnline.Image;
                                        pictOnline.Image = bitmap;
                                        if (oldImage != null && oldImage != bitmap)
                                        {
                                            oldImage.Dispose();
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        System.Diagnostics.Debug.WriteLine("处理图像时发生错误: " + ex);
                                        bitmap.Dispose();
                                    }
                                }
                            }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("ThreadDataInterpreted处理数据时发生错误: " + ex);
            }
        }

        /// <summary>在界面无法接收回调时释放 SDK 创建的图像对象。</summary>
        private static void DisposeImageData(int type, object objData)
        {
            if (type == 1 || type == 2)
            {
                Bitmap bitmap = objData as Bitmap;
                if (bitmap != null)
                {
                    bitmap.Dispose();
                }
            }
        }

        /// <summary>对原始体积百分比执行中位数去噪、EMA 平滑和显示死区控制。</summary>
        private float StabilizeVolume(float rawVolume)
        {
            rawVolume = Math.Max(0f, Math.Min(100f, rawVolume));

            if (!_hasStableVolume || Math.Abs(rawVolume - _emaVolume) >= VolumeJumpThreshold)
            {
                _volumeWindow.Clear();
                _volumeWindow.Enqueue(rawVolume);
                _emaVolume = rawVolume;
                _displayedVolume = rawVolume;
                _hasStableVolume = true;
                return _displayedVolume;
            }

            _volumeWindow.Enqueue(rawVolume);
            while (_volumeWindow.Count > VolumeWindowSize)
            {
                _volumeWindow.Dequeue();
            }

            // 排序副本后取中位数，避免改变 Queue 中保留的时间顺序。
            List<float> sortedWindow = new List<float>(_volumeWindow);
            sortedWindow.Sort();
            int middleIndex = sortedWindow.Count / 2;
            float median = sortedWindow.Count % 2 == 0
                ? (sortedWindow[middleIndex - 1] + sortedWindow[middleIndex]) / 2f
                : sortedWindow[middleIndex];

            _emaVolume = VolumeEmaAlpha * median + VolumeEmaRetention * _emaVolume;
            if (Math.Abs(_emaVolume - _displayedVolume) >= VolumeDisplayDeadband
                || _emaVolume <= 0.05f
                || _emaVolume >= 99.95f)
            {
                _displayedVolume = _emaVolume;
            }

            return _displayedVolume;
        }

        /// <summary>清除体积稳定器状态，使下一次有效测量立即建立新基准。</summary>
        private void ResetVolumeStabilizer()
        {
            _volumeWindow.Clear();
            _hasStableVolume = false;
            _emaVolume = 0f;
            _displayedVolume = 0f;
        }

        private void btnStart_Click(object sender, EventArgs e)
        {
            sieansVolumeSDK.ConnectCamera("");
            btnStop.Enabled = true;
            btnStart.Enabled = false;
        }

        /// <summary>停止相机采集并清除上一轮体积稳定状态。</summary>
        private void btnStop_Click(object sender, EventArgs e)
        {
            ResetVolumeStabilizer();
            sieansVolumeSDK.Stop();
            btnStop.Enabled = false;
            btnStart.Enabled = true;
        }

        private void btn_mode_Click(object sender, EventArgs e)
        {

        }

        void uploadmeasure(string errorCode, string Volume)
        {
            if (_uploader == null) return;

            // 仍在 UI 线程，安全读取控件文本
            var payload = new MeasurementPayload
            {
                operationPointCode = RunMain.DeviceNo,
                errorCode = errorCode ?? string.Empty,
                cameraSerial = lblSerialNo.Text ?? string.Empty,
                length = volune?.length ?? 0,
                width = volune?.width ?? 0,
                height = volune?.height ?? 0,
                volume = Volume ?? "0"
            };

            _uploader.Update(payload);  // O(1) 引用替换，立即返回，不卡 UI
        }

        private void btnSwitch_Click(object sender, EventArgs e)
        {
            dispDepthType = !dispDepthType;
            btnCheckSafe.Enabled = !dispDepthType;
            btnCheckBack.Enabled = !dispDepthType;
            btnCal.Enabled = !dispDepthType;
            btnGetVolume.Enabled = !dispDepthType;
        }

        private void btnCheckSafe_Click(object sender, EventArgs e)
        {
            type = 0;
        }

        private void btnCheckBack_Click(object sender, EventArgs e)
        {
            type = 1;
        }


        Point start; //画框的起始点
        bool blnDraw;//判断是否绘制<br>
        Rectangle rect;


        private int type = -1;

        /// <summary>开始新的 ROI 拖拽，并清除上一次选择框。</summary>
        private void pictOnline_MouseDown(object sender, MouseEventArgs e)
        {
            start = e.Location;
            rect = Rectangle.Empty;
            blnDraw = true;
            pictOnline.Invalidate();
        }

        /// <summary>校验 ROI 后按图像比例保存；无效或过小的选择不会写入 SDK。</summary>
        private void pictOnline_MouseUp(object sender, MouseEventArgs e)
        {
            if (!blnDraw)
            {
                return;
            }

            blnDraw = false;
            try
            {
                if (type < 0 || rect.Width <= 5 || rect.Height <= 5
                    || pictOnline.Width <= 0 || pictOnline.Height <= 0)
                {
                    return;
                }

                RearInfo rearInfo = new RearInfo();
                rearInfo.left = rect.Left * 640 / pictOnline.Width;
                rearInfo.top = rect.Top * 480 / pictOnline.Height;
                rearInfo.width = rect.Width * 640 / pictOnline.Width;
                rearInfo.height = rect.Height * 480 / pictOnline.Height;
                String filePath = @"./Config/volume.ini";
                IniUtility ini = new IniUtility(filePath);

                if (type == 0)
                {
                    ini.WriteValue("SafeROI", "left", rearInfo.left + "");
                    ini.WriteValue("SafeROI", "top", rearInfo.top + "");
                    ini.WriteValue("SafeROI", "width", rearInfo.width + "");
                    ini.WriteValue("SafeROI", "height", rearInfo.height + "");
                    sieansVolumeSDK.WriteParam("safe", rearInfo);
                }
                else if (type == 1)
                {
                    ini.WriteValue("BackROI", "left", rearInfo.left + "");
                    ini.WriteValue("BackROI", "top", rearInfo.top + "");
                    ini.WriteValue("BackROI", "width", rearInfo.width + "");
                    ini.WriteValue("BackROI", "height", rearInfo.height + "");
                    sieansVolumeSDK.WriteParam("back", rearInfo);
                }
            }
            finally
            {
                type = -1;
                pictOnline.Invalidate();
            }
        }

        private void pictOnline_Paint(object sender, PaintEventArgs e)
        {
            if (blnDraw)
            {
                if (pictOnline.Image != null)
                {
                    if (rect != null && rect.Width > 0 && rect.Height > 0)
                    {
                        using (Pen pen = new Pen(Color.Red, 3))
                        {
                            e.Graphics.DrawRectangle(pen, rect);//重新绘制颜色为红色
                        }
                    }
                }
            }
        }

        private void pictOnline_MouseMove(object sender, MouseEventArgs e)
        {
            if (blnDraw)
            {
                if (e.Button != MouseButtons.Left)//判断是否按下左键
                    return;
                Point tempEndPoint = e.Location; //记录框的位置和大小
                rect.Location = new Point(
                Math.Min(start.X, tempEndPoint.X),
                Math.Min(start.Y, tempEndPoint.Y));
                rect.Size = new Size(
                Math.Abs(start.X - tempEndPoint.X),
                Math.Abs(start.Y - tempEndPoint.Y));
                pictOnline.Invalidate();
            }
        }

        /// <summary>重置背景并清除上一轮体积稳定状态。</summary>
        private void btnCal_Click(object sender, EventArgs e)
        {
            ResetVolumeStabilizer();
            sieansVolumeSDK.ResetBG();
        }

        private void btnGetVolume_Click(object sender, EventArgs e)
        {
            sieansVolumeSDK.Cal(0);
        }

        /// <summary>保存设置，并在请求地址变化时立即替换后台上传器。</summary>
        private void btn_setting_Click(object sender, EventArgs e)
        {
            string oldRequestUrl = Settings.Default.RequestUrl;
            using (FormSet formSet = new FormSet())
            {
                formSet.ShowDialog();
            }

            ApplyLocalization();

            sieansVolumeSDK.setting = RunMain.setting;
            sieansVolumeSDK.SaveConfigure();
            sieansVolumeSDK.WriteParam("setting", RunMain.setting);

            string newRequestUrl = Settings.Default.RequestUrl;
            if (!string.Equals(oldRequestUrl, newRequestUrl, StringComparison.Ordinal))
            {
                ReplaceUploader(newRequestUrl);
            }
        }

        private void pictOnline_Click(object sender, EventArgs e)
        {

        }

        private void btn_help_Click(object sender, EventArgs e)
        {

        }
        private BgHttpUploader _uploader;

        /// <summary>启动相机，并根据当前配置创建后台上传器。</summary>
        private void FormStart_Load(object sender, EventArgs e)
        {
            btnStart_Click(null, null);
            ReplaceUploader(Settings.Default.RequestUrl);
        }

        /// <summary>释放旧上传器，并仅在地址非空时创建新实例。</summary>
        private void ReplaceUploader(string requestUrl)
        {
            BgHttpUploader oldUploader = _uploader;
            _uploader = null;
            if (oldUploader != null)
            {
                oldUploader.Dispose();
            }

            string baseUrl = requestUrl == null ? string.Empty : requestUrl.Trim();
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                _uploader = new BgHttpUploader(baseUrl, timeoutMs: 600, checkPeriodMs: 250);
            }
        }

        /// <summary>关闭窗口前停止 SDK 线程、反初始化原生库，并释放托管资源。</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                if (sieansVolumeSDK != null)
                {
                    try
                    {
                        sieansVolumeSDK.DeConnectCamera(null);
                    }
                    finally
                    {
                        sieansVolumeSDK.DataInterpreted -= ThreadDataInterpreted;
                        sieansVolumeSDK.StateReceived -= ThreadStateReceived;
                        sieansVolumeSDK.Deinit();
                    }
                }

                ReplaceUploader(null);

                if (pictOnline.Image != null)
                {
                    Image oldImage = pictOnline.Image;
                    pictOnline.Image = null;
                    oldImage.Dispose();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"FormStart关闭时发生错误: {ex}");
            }
            finally
            {
                base.OnFormClosing(e);
            }
        }
    }
}
