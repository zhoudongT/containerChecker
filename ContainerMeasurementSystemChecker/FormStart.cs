using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    /// <summary>承载相机画面、测量遥测、ROI 操作、后台上传和设备生命周期的主窗口。</summary>
    public partial class FormStart : Form
    {
        private enum WarnState
        {
            None,
            Normal,
            OverHeight
        }

        bool dispDepthType = true;
        SieansVolumeSDK sieansVolumeSDK;

        private WarnState _lastWarnState = WarnState.None;

        private const int VolumeWindowSize = 5;
        private const float VolumeEmaAlpha = 0.35f;
        private const float VolumeEmaRetention = 0.65f;
        private const float VolumeJumpThreshold = 8.0f;
        private const float VolumeDisplayDeadband = 0.5f;
        private readonly Queue<float> _volumeWindow = new Queue<float>();
        private bool _hasStableVolume;
        private float _emaVolume;
        private float _displayedVolume;
        private readonly object _cameraLifecycleSync = new object();
        private readonly object _cameraDataTimeSync = new object();
        private DateTime _lastCameraDataTime = DateTime.Now;
        private DateTime _lastTickUtc = DateTime.UtcNow;
        private System.Windows.Forms.Timer _cameraWatchdogTimer;
        private System.Windows.Forms.Timer _suspendDetectTimer;
        private PowerManager _powerManager;
        private bool _isRestartingCamera;
        private volatile bool _cameraShouldRun;
        private volatile bool _isClosing;
        private Icon _trayIcon;
        private IntPtr _trayIconHandle = IntPtr.Zero;
        private bool _isDraggingHeader;
        private Point _headerDragOffset;
        private string _statusTextKey = "Status.Ready";

        /// <summary>加载已保存语言，初始化界面和 SDK，并应用当前语言文本。</summary>
        public FormStart()
        {
            LanguageManager.LoadSavedLanguage();
            InitializeComponent();
            sieansVolumeSDK = new SieansVolumeSDK();

            btnCheckSafe.Enabled = !dispDepthType;
            btnCheckBack.Enabled = !dispDepthType;
            btnCal.Enabled = !dispDepthType;
            btnGetVolume.Enabled = !dispDepthType;
            sieansVolumeSDK.DataInterpreted += new SieansVolumeSDK.DataInterpretHandler(ThreadDataInterpreted);
            sieansVolumeSDK.StateReceived += new SieansVolumeSDK.StateReceiveHandler(ThreadStateReceived);

            InitializeConfig();
            ApplyLocalization();
            UpdateViewModeUi();
            UpdateClock();
        }

        /// <summary>刷新主窗口全部静态文本、语言切换按钮和动态警告状态。</summary>
        private void ApplyLocalization()
        {
            bool showsDefaultAlert = alertMessage.Text == "暂无警告"
                || alertMessage.Text == "No warnings"
                || alertMessage.Text == "就绪"
                || alertMessage.Text == "Ready";
            LanguageManager.ApplyLanguage(this);
            btn_lang.Text = LanguageManager.GetText("Language.Toggle");
            notifyIcon.Text = LanguageManager.GetText("Tray.Tooltip");
            ApplyWarnStateText();
            UpdateViewModeUi();
            RefreshStationAndServerInfo();

            if (!string.IsNullOrEmpty(_statusTextKey))
            {
                alertMessage.Text = LanguageManager.GetText(_statusTextKey);
            }
            else if (showsDefaultAlert)
            {
                _statusTextKey = "Status.Ready";
                alertMessage.Text = LanguageManager.GetText("Status.Ready");
                alertMessage.Status = ModernStatusKind.Info;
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
                lblWarn.ForeColor = Color.FromArgb(220, 38, 38);
                warnCard.FillColor = Color.FromArgb(254, 242, 242);
                warnCard.BorderColor = Color.FromArgb(254, 202, 202);
            }
            else if (_lastWarnState == WarnState.Normal)
            {
                lblWarn.Text = LanguageManager.GetText("Warning.Normal");
                lblWarn.ForeColor = Color.FromArgb(5, 150, 105);
                warnCard.FillColor = Color.FromArgb(236, 253, 245);
                warnCard.BorderColor = Color.FromArgb(167, 243, 208);
            }
            else
            {
                lblWarn.Text = LanguageManager.GetText("Warning.None");
                lblWarn.ForeColor = Color.FromArgb(100, 116, 139);
                warnCard.FillColor = Color.FromArgb(248, 250, 252);
                warnCard.BorderColor = Color.FromArgb(226, 232, 240);
            }
        }

        /// <summary>同步 RGB/Depth 分段按钮、画面标题和仅深度模式可用的 ROI 操作。</summary>
        private void UpdateViewModeUi()
        {
            btnRgb.IsActive = dispDepthType;
            btnDepth.IsActive = !dispDepthType;
            btnCheckSafe.Enabled = !dispDepthType;
            btnCheckBack.Enabled = !dispDepthType;
            btnCal.Enabled = !dispDepthType;
            btnGetVolume.Enabled = !dispDepthType;
            lblViewMode.Text = LanguageManager.GetText(
                dispDepthType ? "FormStart.View.Rgb" : "FormStart.View.Depth");
            UpdateRoiButtonStates();
        }

        /// <summary>按当前 ROI 绘制模式突出检测区或背景区按钮。</summary>
        private void UpdateRoiButtonStates()
        {
            btnCheckSafe.IsActive = type == 0;
            btnCheckBack.IsActive = type == 1;
        }

        /// <summary>把运行站点和规范化服务器地址刷新到设备信息卡。</summary>
        private void RefreshStationAndServerInfo()
        {
            lblDeviceNo.Text = string.IsNullOrWhiteSpace(RunMain.DeviceNo) ? "—" : RunMain.DeviceNo;
            string requestUrl = Settings.Default.RequestUrl == null
                ? string.Empty
                : Settings.Default.RequestUrl.Trim();
            lblServerInfo.Text = string.IsNullOrWhiteSpace(requestUrl)
                ? LanguageManager.GetText("FormStart.Server.Off")
                : requestUrl;
        }

        /// <summary>从 INI 读取站点与箱规配置，缺失或损坏时恢复既有默认值。</summary>
        private void InitializeConfig()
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
                        RunMain.CantianerWidth = 400;

                    if (int.TryParse(ini.ReadValue("DeviceInfo", "CantianerHeight"), out int height))
                        RunMain.CantianerHeight = height;
                    else
                        RunMain.CantianerHeight = 300;
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"读取配置文件失败: {ex}");
                    // 使用默认值
                    RunMain.DeviceNo = "101";
                    RunMain.CantianerLength = 600;
                    RunMain.CantianerWidth = 400;
                    RunMain.CantianerHeight = 300;
                }
            } else {

                RunMain.DeviceNo = "101";
                ini.WriteValue("DeviceInfo", "DeviceNo","101");
                RunMain.CantianerLength = 600;
                ini.WriteValue("DeviceInfo", "CantianerLength", "600");
                //底部滤波
                RunMain.CantianerWidth = 400;
                ini.WriteValue("DeviceInfo", "CantianerWidth", "400");
                RunMain.CantianerHeight = 300;
                ini.WriteValue("DeviceInfo", "CantianerHeight", "300");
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
                alertMessage.Status = ModernStatusKind.Success;
                _statusTextKey = "Status.CameraConnected";
                alertMessage.Text = LanguageManager.GetText("Status.CameraConnected");
                btnStart.Enabled = false;
                btnStop.Enabled = true;
            }
        }
        String messageCode = "";
        ResultVolume volune = new ResultVolume();

        /// <summary>把 SDK 数据切回 UI 线程，并接管或释放回调传入的 Bitmap。</summary>
        private void ThreadDataInterpreted(int type, object objData)
        {
            if (type == 0 || type == 1 || type == 2)
            {
                MarkCameraDataReceived();
            }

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
                                    alertMessage.Status = ModernStatusKind.Warn;
                                    _statusTextKey = null;
                                    alertMessage.Text = objData.ToString();
                                    volumeBar.Value = 0f;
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
                                    _statusTextKey = null;
                                    if (objData.ToString().IndexOf("ERROR") >= 0)
                                    {
                                        ResetVolumeStabilizer();
                                        alertMessage.Status = ModernStatusKind.Error;
                                        volumeBar.Value = 0f;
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
                                        alertMessage.Status = ModernStatusKind.Success;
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

                                    if (Math.Abs(RunMain.CantianerLength - length) >= 15 || Math.Abs(RunMain.CantianerWidth - width) >= 15)
                                    {
                                        alertMessage.Status = ModernStatusKind.Error;
                                        _statusTextKey = null;
                                        alertMessage.Text = "OVER_HEIGHT";
                                        SetWarnState(WarnState.OverHeight);
                                        lblSize.Text = Math.Round(containerInfo.length, 0) + " x " + Math.Round(containerInfo.width, 0);
                                        lblAmount.Text = "0 %";
                                        volumeBar.Value = 0f;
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
                                        volumeBar.Value = stableVolume;
                                        alertMessage.Status = containerInfo.highFlag
                                            ? ModernStatusKind.Warn
                                            : ModernStatusKind.Success;
                                        _statusTextKey = string.IsNullOrEmpty(messageCode)
                                            ? "Status.MeasureSuccess"
                                            : null;
                                        alertMessage.Text = string.IsNullOrEmpty(_statusTextKey)
                                            ? messageCode
                                            : LanguageManager.GetText(_statusTextKey);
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

        /// <summary>删除当前工作目录或应用目录中的背景点云文件。</summary>
        private static void DeleteBackgroundPlyFile()
        {
            string[] paths =
            {
                Path.Combine(Environment.CurrentDirectory, "background.ply"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "background.ply")
            };

            for (int i = 0; i < paths.Length; i++)
            {
                if (i > 0 && string.Equals(paths[i], paths[0], StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (File.Exists(paths[i]))
                {
                    try
                    {
                        File.Delete(paths[i]);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("删除 background.ply 失败: " + ex);
                    }
                }
            }
        }

        /// <summary>启动相机采集并记录看门狗应维持的运行状态。</summary>
        private void btnStart_Click(object sender, EventArgs e)
        {
            lock (_cameraLifecycleSync)
            {
                sieansVolumeSDK.ConnectCamera("");
                _cameraShouldRun = true;
            }

            MarkCameraDataReceived();
            btnStop.Enabled = true;
            btnStart.Enabled = false;
        }

        /// <summary>停止相机采集并清除上一轮体积稳定状态。</summary>
        private void btnStop_Click(object sender, EventArgs e)
        {
            ResetVolumeStabilizer();
            lock (_cameraLifecycleSync)
            {
                _cameraShouldRun = false;
                sieansVolumeSDK.Stop();
            }

            btnStop.Enabled = false;
            btnStart.Enabled = true;
        }

        /// <summary>把最新测量快照交给后台上传器；未配置服务器时直接返回。</summary>
        private void uploadmeasure(string errorCode, string Volume)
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

        /// <summary>根据分段按钮选择 RGB 或 Depth 画面，并同步深度专用操作状态。</summary>
        private void ViewMode_Click(object sender, EventArgs e)
        {
            dispDepthType = sender == btnRgb;
            UpdateViewModeUi();
        }

        /// <summary>进入检测区域 ROI 绘制模式。</summary>
        private void btnCheckSafe_Click(object sender, EventArgs e)
        {
            type = 0;
            UpdateRoiButtonStates();
        }

        /// <summary>进入背景区域 ROI 绘制模式。</summary>
        private void btnCheckBack_Click(object sender, EventArgs e)
        {
            type = 1;
            UpdateRoiButtonStates();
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
                UpdateRoiButtonStates();
                pictOnline.Invalidate();
            }
        }

        /// <summary>在拖拽期间把当前 ROI 选择框叠加到相机画面。</summary>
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

        /// <summary>按鼠标当前位置更新 ROI 矩形并触发画面重绘。</summary>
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
            DeleteBackgroundPlyFile();
            ResetVolumeStabilizer();
            sieansVolumeSDK.ResetBG();
        }

        /// <summary>请求 SDK 执行一次容积计算。</summary>
        private void btnGetVolume_Click(object sender, EventArgs e)
        {
            sieansVolumeSDK.Cal(0);
        }

        /// <summary>保存设置，并在请求地址变化时立即替换后台上传器。</summary>
        private void btn_setting_Click(object sender, EventArgs e)
        {
            string oldRequestUrl = Settings.Default.RequestUrl;
            DialogResult result;
            bool resetRoi;
            using (FormSet formSet = new FormSet())
            {
                result = formSet.ShowDialog(this);
                resetRoi = formSet.ResetRoiRequested;
            }

            if (result != DialogResult.OK)
            {
                return;
            }

            sieansVolumeSDK.setting = RunMain.setting;
            sieansVolumeSDK.SaveConfigure();
            sieansVolumeSDK.WriteParam("setting", RunMain.setting);

            if (resetRoi)
            {
                sieansVolumeSDK.ResetRoiToFactoryDefaults();
                ResetVolumeStabilizer();
            }

            string newRequestUrl = Settings.Default.RequestUrl;
            if (!string.Equals(oldRequestUrl, newRequestUrl, StringComparison.Ordinal))
            {
                ReplaceUploader(newRequestUrl);
            }

            ApplyLocalization();
            RefreshStationAndServerInfo();
        }

        /// <summary>保留画面单击事件入口，ROI 操作由鼠标拖拽事件处理。</summary>
        private void pictOnline_Click(object sender, EventArgs e)
        {
        }

        /// <summary>把主窗口隐藏到系统托盘。</summary>
        private void btn_help_Click(object sender, EventArgs e)
        {
            MinimizeToTray();
        }

        /// <summary>关闭按钮触发标准窗体关闭流程，以统一释放 SDK 和托盘资源。</summary>
        private void btn_close_Click(object sender, EventArgs e)
        {
            Close();
        }

        /// <summary>每秒刷新标题栏时间与日期。</summary>
        private void ClockTimer_Tick(object sender, EventArgs e)
        {
            UpdateClock();
        }

        /// <summary>使用本地时间更新标题栏的 24 小时时钟。</summary>
        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            lblClockTime.Text = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            lblClockDate.Text = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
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

        /// <summary>拖动标题栏时移动主窗口。</summary>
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

        private BgHttpUploader _uploader;

        /// <summary>启动电源保活、运行监测、相机采集和后台上传器。</summary>
        private void FormStart_Load(object sender, EventArgs e)
        {
            RefreshStationAndServerInfo();
            _powerManager = new PowerManager();
            _powerManager.PowerModeChanged += OnPowerModeChanged;
            _powerManager.PreventSleep();

            _cameraWatchdogTimer = new System.Windows.Forms.Timer();
            _cameraWatchdogTimer.Interval = 1000;
            _cameraWatchdogTimer.Tick += CameraWatchdog_Tick;
            _cameraWatchdogTimer.Start();

            _lastTickUtc = DateTime.UtcNow;
            _suspendDetectTimer = new System.Windows.Forms.Timer();
            _suspendDetectTimer.Interval = 5000;
            _suspendDetectTimer.Tick += SuspendDetectTimer_Tick;
            _suspendDetectTimer.Start();

            btnStart_Click(null, null);
            ReplaceUploader(Settings.Default.RequestUrl);
        }

        /// <summary>隐藏主窗口，初始化托盘图标并显示当前语言的后台运行提示。</summary>
        private void MinimizeToTray()
        {
            EnsureTrayIcon();
            notifyIcon.Text = LanguageManager.GetText("Tray.Tooltip");
            notifyIcon.Visible = true;
            Hide();
            notifyIcon.ShowBalloonTip(
                2000,
                LanguageManager.GetText("Tray.Title"),
                LanguageManager.GetText("Tray.MinimizedTip"),
                ToolTipIcon.Info);
        }

        /// <summary>从系统托盘恢复主窗口并重新获得输入焦点。</summary>
        private void RestoreFromTray()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            notifyIcon.Visible = false;
        }

        /// <summary>响应托盘左键单击并恢复主窗口。</summary>
        private void notifyIcon_MouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                RestoreFromTray();
            }
        }

        /// <summary>按需从应用位图资源创建托盘图标及其原生句柄。</summary>
        private void EnsureTrayIcon()
        {
            if (_trayIcon != null)
            {
                return;
            }

            _trayIconHandle = Properties.Resources.icon_logo.GetHicon();
            _trayIcon = Icon.FromHandle(_trayIconHandle);
            notifyIcon.Icon = _trayIcon;
        }

        /// <summary>每秒检查相机数据流，连续十秒无数据时在后台重启相机。</summary>
        private void CameraWatchdog_Tick(object sender, EventArgs e)
        {
            if (IsDisposed || !IsHandleCreated || !btnStop.Enabled || _isRestartingCamera)
            {
                return;
            }

            if ((DateTime.Now - GetLastCameraDataTime()).TotalSeconds < 10.0)
            {
                return;
            }

            _isRestartingCamera = true;
            ResetVolumeStabilizer();
            Task.Run(
                () =>
                {
                    try
                    {
                        lock (_cameraLifecycleSync)
                        {
                            sieansVolumeSDK.DeConnectCamera("");
                            Thread.Sleep(500);
                            if (!_isClosing && !IsDisposed && _cameraShouldRun)
                            {
                                sieansVolumeSDK.ConnectCamera("");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine("相机看门狗重启失败: " + ex);
                    }
                    finally
                    {
                        CompleteCameraRestartOnUiThread();
                    }
                });
        }

        /// <summary>在 UI 线程结束相机重启状态，并重新开始十秒无数据计时。</summary>
        private void CompleteCameraRestartOnUiThread()
        {
            if (_isClosing || IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(
                    new Action(
                        () =>
                        {
                            MarkCameraDataReceived();
                            _isRestartingCamera = false;
                        }));
            }
            catch (InvalidOperationException)
            {
                // 窗口关闭期间句柄可能在检查后销毁，无需再更新 UI 状态。
            }
        }

        /// <summary>定期刷新防休眠请求，并通过计时跳变识别未收到系统事件的恢复场景。</summary>
        private void SuspendDetectTimer_Tick(object sender, EventArgs e)
        {
            DateTime currentTickUtc = DateTime.UtcNow;
            _powerManager.RefreshPreventSleep();

            if ((currentTickUtc - _lastTickUtc).TotalSeconds > 15.0)
            {
                MarkCameraDataReceived();
                if (Visible)
                {
                    Refresh();
                }
            }

            _lastTickUtc = currentTickUtc;
        }

        /// <summary>在系统恢复后安全地重置相机无数据计时。</summary>
        private void OnPowerModeChanged(object sender, Microsoft.Win32.PowerModeChangedEventArgs e)
        {
            if (e.Mode != Microsoft.Win32.PowerModes.Resume || _isClosing || IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                if (!IsHandleCreated)
                {
                    return;
                }

                try
                {
                    BeginInvoke(new Action(MarkCameraDataReceived));
                }
                catch (InvalidOperationException)
                {
                    // 窗口关闭期间句柄可能在检查后销毁，无需再更新时间。
                }
                return;
            }

            MarkCameraDataReceived();
        }

        /// <summary>记录最近一次相机帧、测量结果或恢复事件的本地时间。</summary>
        private void MarkCameraDataReceived()
        {
            lock (_cameraDataTimeSync)
            {
                _lastCameraDataTime = DateTime.Now;
            }
        }

        /// <summary>线程安全地读取最近一次相机数据时间。</summary>
        private DateTime GetLastCameraDataTime()
        {
            lock (_cameraDataTimeSync)
            {
                return _lastCameraDataTime;
            }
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

        /// <summary>在无边框主窗口外沿绘制一像素冷灰边框。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen pen = new Pen(Color.FromArgb(203, 213, 225), 1f))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            }
        }

        /// <summary>关闭窗口前停止 SDK 线程、反初始化原生库，并释放托管资源。</summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _isClosing = true;
            _cameraShouldRun = false;

            try
            {
                DisposeOperationalResources();

                if (sieansVolumeSDK != null)
                {
                    lock (_cameraLifecycleSync)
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

        /// <summary>停止运行监测，并释放电源管理器、托盘组件和原生图标句柄。</summary>
        private void DisposeOperationalResources()
        {
            if (_cameraWatchdogTimer != null)
            {
                _cameraWatchdogTimer.Stop();
                _cameraWatchdogTimer.Tick -= CameraWatchdog_Tick;
                _cameraWatchdogTimer.Dispose();
                _cameraWatchdogTimer = null;
            }

            if (_suspendDetectTimer != null)
            {
                _suspendDetectTimer.Stop();
                _suspendDetectTimer.Tick -= SuspendDetectTimer_Tick;
                _suspendDetectTimer.Dispose();
                _suspendDetectTimer = null;
            }

            if (_powerManager != null)
            {
                _powerManager.PowerModeChanged -= OnPowerModeChanged;
                _powerManager.Dispose();
                _powerManager = null;
            }

            notifyIcon.Visible = false;
            notifyIcon.Icon = null;
            notifyIcon.Dispose();

            if (_trayIcon != null)
            {
                _trayIcon.Dispose();
                _trayIcon = null;
            }

            if (_trayIconHandle != IntPtr.Zero)
            {
                DestroyIcon(_trayIconHandle);
                _trayIconHandle = IntPtr.Zero;
            }
        }

        /// <summary>释放由 Bitmap.GetHicon 创建的原生图标句柄。</summary>
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);
    }
}
