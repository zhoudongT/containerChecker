using RestSharp;
using SieansCommon;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Vanara.PInvoke;
using ContainerMeasurementSystem.Properties;
using System.IO;
using System.Data.SqlTypes;

namespace ContainerMeasurementSystem
{
    public partial class FormStart : AntdUI.Window
    {
        bool dispDepthType = true;
        SieansVolumeSDK sieansVolumeSDK;
        public FormStart()
        {
            InitializeComponent();
            sieansVolumeSDK = new SieansVolumeSDK();

            btnCheckSafe.Enabled = !dispDepthType;
            btnCheckBack.Enabled = !dispDepthType;
            btnCal.Enabled = !dispDepthType;
            btnGetVolume.Enabled = !dispDepthType;
            sieansVolumeSDK.DataInterpreted += new SieansVolumeSDK.DataInterpretHandler(ThreadDataInterpreted);
            sieansVolumeSDK.StateReceived += new SieansVolumeSDK.StateReceiveHandler(ThreadStateReceived);

            initConfig();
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

        private void ThreadStateReceived(bool connected, object objValue)
        {
            if (this.IsHandleCreated)
            {
                if (this.InvokeRequired)
                {
                    Action<bool, object> dlgt = ThreadStateReceived;
                    this.BeginInvoke(dlgt, new object[] { connected, objValue });
                }
                else
                {
                    this.BeginInvoke((EventHandler)delegate
                    {
                        if (connected)
                        {
                            alertMessage.Icon = AntdUI.TType.Success;
                            btnStart.Enabled = false;
                            btnStop.Enabled = true;
                        }
                    });
                }
            }
        }
        String messageCode = "";
        ResultVolume volune = new ResultVolume();
        private void ThreadDataInterpreted(int type, object objData)
        {
            if (this.IsHandleCreated)
            {
                if (this.InvokeRequired)
                {
                    Action<int, object> dlgt = ThreadDataInterpreted;
                    this.BeginInvoke(dlgt, new object[] { type, objData });
                }
                else
                {
                    this.BeginInvoke((EventHandler)delegate
                    {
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
                                    lblAmount.Text = Math.Round(containerInfo.volume, 1) + " %";
                                    lblTimeout.Text = Math.Round(containerInfo.timeout, 0) + " ms";

                                    float length = (containerInfo.length > containerInfo.width) ? containerInfo.length : containerInfo.width;
                                    float width = (containerInfo.length > containerInfo.width) ? containerInfo.width : containerInfo.length;

                                    if (Math.Abs(RunMain.CantianerLength - length) >= 8 || Math.Abs(RunMain.CantianerWidth - width) >= 8)
                                    {
                                        alertMessage.Icon = AntdUI.TType.Error;
                                        volune.volume = 0;
                                        volune.length = 0;
                                        volune.width = 0;
                                        volune.height = 0;
                                        uploadmeasure("OVER_HEIGHT", Math.Round(containerInfo.volume, 1) + "");
                                    }
                                    else
                                    {


                                        if (containerInfo.highFlag)
                                        {
                                            lblWarn.Text = "超高";
                                            lblWarn.ForeColor = Color.Red;
                                            messageCode = "OVER_HEIGHT";

                                        }
                                        else
                                        {
                                            lblWarn.Text = "正常";
                                            lblWarn.ForeColor = Color.Green;
                                        }
                                        lblSize.Text = Math.Round(containerInfo.length, 0) + " x " + Math.Round(containerInfo.width, 0);
                                        uploadmeasure(messageCode, Math.Round(containerInfo.volume, 1) + "");
                                    }
                                }
                            }
                            else
                            {
                                if (dispDepthType)
                                {
                                    if (type == 1)
                                    {
                                        Bitmap bpm = objData as Bitmap;
                                        if (bpm != null)
                                        {
                                            try
                                            {
                                                // 释放旧的图片资源
                                                var oldImage = pictOnline.Image;
                                                
                                                using (Graphics g = Graphics.FromImage(bpm))
                                                using (Font drawFont = new Font("simhei", 12F, System.Drawing.FontStyle.Bold))
                                                using (Pen pen = new Pen(Color.Blue, 3))
                                                using (GraphicsPath myPathTop = new GraphicsPath())
                                                using (SolidBrush drawBrush = new SolidBrush(Color.Blue))
                                                {
                                                    pen.DashStyle = DashStyle.Solid;
                                                    g.SmoothingMode = SmoothingMode.HighQuality;//去掉锯齿
                                                    g.CompositingQuality = CompositingQuality.HighQuality;//合成图像的质量
                                                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;//去掉文字的锯齿
                                                }

                                                pictOnline.Image = bpm;
                                                
                                                // 释放旧图片
                                                if (oldImage != null && oldImage != bpm)
                                                {
                                                    oldImage.Dispose();
                                                }
                                            }
                                            catch (Exception err)
                                            {
                                                System.Diagnostics.Debug.WriteLine($"处理深度图像时发生错误: {err}");
                                                // 如果处理失败，释放bitmap
                                                bpm?.Dispose();
                                            }
                                        }
                                    }
                                } else {
                                    if (type == 2)
                                    {
                                        Bitmap bpm = objData as Bitmap;
                                        if (bpm != null)
                                        {
                                            try
                                            {
                                                // 释放旧的图片资源
                                                var oldImage = pictOnline.Image;
                                                
                                                using (Graphics g = Graphics.FromImage(bpm))
                                                using (Font drawFont = new Font("simhei", 12F, System.Drawing.FontStyle.Bold))
                                                using (Pen pen = new Pen(Color.Blue, 3))
                                                using (GraphicsPath myPathTop = new GraphicsPath())
                                                using (SolidBrush drawBrush = new SolidBrush(Color.Blue))
                                                {
                                                    pen.DashStyle = DashStyle.Solid;
                                                    g.SmoothingMode = SmoothingMode.HighQuality;//去掉锯齿
                                                    g.CompositingQuality = CompositingQuality.HighQuality;//合成图像的质量
                                                    g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;//去掉文字的锯齿
                                                }

                                                pictOnline.Image = bpm;
                                                
                                                // 释放旧图片
                                                if (oldImage != null && oldImage != bpm)
                                                {
                                                    oldImage.Dispose();
                                                }
                                            }
                                            catch (Exception err)
                                            {
                                                System.Diagnostics.Debug.WriteLine($"处理彩色图像时发生错误: {err}");
                                                // 如果处理失败，释放bitmap
                                                bpm?.Dispose();
                                            }
                                        }
                                    }
                                }
                            }
                        }
                        catch (Exception err)
                        {
                            System.Diagnostics.Debug.WriteLine($"ThreadDataInterpreted处理数据时发生错误: {err}");
                        }
                        // 移除频繁的GC.Collect()调用，让GC自动管理内存
                        // GC.Collect();
                    });
                }
            }
        }
        private void btnStart_Click(object sender, EventArgs e)
        {
            sieansVolumeSDK.ConnectCamera("");
            btnStop.Enabled = true;
            btnStart.Enabled = false;
        }

        private void btnStop_Click(object sender, EventArgs e)
        {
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
        //DateTime latuploadtime = DateTime.Now;
        //bool uploadalready = true;
        //void uploadmeasure(String errorCode,String Volume) {
        //    try
        //    {
        //        if (latuploadtime.AddMilliseconds(1000) < DateTime.Now && uploadalready)
        //        {
        //            uploadalready = false;
        //            if (Settings.Default.RequestUrl.Trim().Length > 0)
        //            {
        //                String body = "{\"operationPointCode\":\"" + RunMain.DeviceNo + "\",\"errorCode\":\"" + errorCode + "\",\"cameraSerial\":\"" + lblSerialNo.Text + "\",\"length\":" + volune.length + ",\"width\":" + volune.width + ",\"height\":" + volune.height + ",\"volume\":" + Volume + "}";
        //                var client = new RestClient();
        //                var request = new RestRequest("http://" + Settings.Default.RequestUrl + "/measure/saveVolume", Method.Post);
        //                request.AddHeader("Content-Type", "application/json");
        //                request.AddStringBody(body, RestSharp.DataFormat.Json);
        //                request.Timeout = TimeSpan.FromMilliseconds(500);
        //                RestResponse response = client.Execute(request);
        //                if (response.Content != null)
        //                {
        //                    latuploadtime = DateTime.Now;
        //                }
        //            }
        //            uploadalready = true;
        //        }
        //    }
        //    catch (Exception ex) {
        //        MessageBox.Show(ex.Message);

        //    }
        //}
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
        Point end;//画框的结束点<br>
        bool blnDraw;//判断是否绘制<br>
        Rectangle rect;


        private int type = -1;

        private void pictOnline_MouseDown(object sender, MouseEventArgs e)
        {
            start = e.Location;
            Invalidate();
            blnDraw = true;
        }
        private void pictOnline_MouseUp(object sender, MouseEventArgs e)
        {
            blnDraw = false; //结束绘制
            RearInfo rearInfo = new RearInfo();
            rearInfo.left = rect.Left * 640 / pictOnline.Width;
            rearInfo.top = rect.Top * 480 / pictOnline.Height;
            rearInfo.width = rect.Width * 640 / pictOnline.Width;
            rearInfo.height = rect.Height * 480 / pictOnline.Height;
            switch (type)
            {
                case 0:
                    {
                        String filePath = @"./Config/volume.ini";
                        IniUtility ini = new IniUtility(filePath);
                        ini.WriteValue("SafeROI", "left", rearInfo.left + "");
                        ini.WriteValue("SafeROI", "top", rearInfo.top + "");
                        ini.WriteValue("SafeROI", "width", rearInfo.width + "");
                        ini.WriteValue("SafeROI", "height", rearInfo.height + "");
                    }
                    sieansVolumeSDK.WriteParam("safe", rearInfo);
                    break;
                case 1:
                    {
                        String filePath = @"./Config/volume.ini";
                        IniUtility ini = new IniUtility(filePath);
                        ini.WriteValue("BackROI", "left", rearInfo.left + "");
                        ini.WriteValue("BackROI", "top", rearInfo.top + "");
                        ini.WriteValue("BackROI", "width", rearInfo.width + "");
                        ini.WriteValue("BackROI", "height", rearInfo.height + "");
                    }
                    sieansVolumeSDK.WriteParam("back", rearInfo);
                    break;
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

        private void btnCal_Click(object sender, EventArgs e)
        {
            sieansVolumeSDK.ResetBG();
        }

        private void btnGetVolume_Click(object sender, EventArgs e)
        {
            sieansVolumeSDK.Cal(0);
        }

        private void btn_setting_Click(object sender, EventArgs e)
        {
            FormSet formSet = new FormSet();
            DialogResult ret =  formSet.ShowDialog();

            sieansVolumeSDK.setting = RunMain.setting;
            sieansVolumeSDK.SaveConfigure();
            sieansVolumeSDK.WriteParam("setting", RunMain.setting);
        }

        private void pictOnline_Click(object sender, EventArgs e)
        {

        }

        private void btn_help_Click(object sender, EventArgs e)
        {

        }
        private BgHttpUploader _uploader;

        private void FormStart_Load(object sender, EventArgs e)
        {
            btnStart_Click(null, null);
            var baseUrl = Settings.Default.RequestUrl?.Trim();
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                _uploader = new BgHttpUploader(baseUrl, timeoutMs: 600, checkPeriodMs: 250);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            try
            {
                // 停止SDK
                if (sieansVolumeSDK != null)
                {
                    sieansVolumeSDK.Stop();
                    // 取消事件订阅
                    sieansVolumeSDK.DataInterpreted -= ThreadDataInterpreted;
                    sieansVolumeSDK.StateReceived -= ThreadStateReceived;
                }

                // 释放上传器
                _uploader?.Dispose();
                _uploader = null;

                // 释放图片资源
                if (pictOnline.Image != null)
                {
                    var oldImage = pictOnline.Image;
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
