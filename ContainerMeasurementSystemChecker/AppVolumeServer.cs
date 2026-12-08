using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ContainerMeasurementSystem
{
    public enum I_SIEANS_LIST
    {
        I_PROPERTY_bool_GRAB_DEPTH = 0x00010101,        // 回调函数，深度图画面
        I_PROPERTY_bool_GRAB_COLOR = 0x00010102,        // 回调函数，彩色图画面
        I_PROPERTY_bool_GRAB_PM = 0x00010104,        // 回调函数，获取量方数据
        I_PROPERTY_bool_SHOW_BACK= 0x00010105,        // 回调函数，获取量方数据
        I_PROPERTY_bool_SHOW_SAFE = 0x00010106,        // 回调函数，获取量方数据

        I_PROPERTY_int_BACK_GROUND_AREA = 0x70000001,   //背景区
        I_PROPERTY_int_SAFE_GROUND_AREA = 0x70000002,   //安全区
        I_PROPERTY_int_ALL_SETTING = 0x70000004,   //设置参数
    };

    public enum I_CMD_RESET
    {
        I_CMD_RESET_BG_IMAGE = 0x30040001,
        I_CMD_CHANGE_MEASURE_MODE = 0x30040002,
        I_CMD_START_MEASURE = 0x30040005,
        I_CMD_STOP_MEASURE = 0x30040006,
    };

    [Serializable]
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct Setting
    {
        //平面拟合
        public float backDistanceThreshold;
        public int backMaxIterations;
        //底部滤波
        public float heightFilter;
        //超高数量报警
        public int heightAlarmCount;
        //体素滤波
        public int volSize;
        //半径滤波
        public float outlierRemovalRadiusSearch;
        public int outlierRemovalMinNeighborsInRadius;

        //检测区域百分比长和宽
        public float checkROILength;
        public float checkROIWidth;

        //截取箱子边沿
        public float filterHeightUpper;
        public float filterHeightDown;
        public float cantainrLength;
        public float cantainrWidth;
        public float cantainrHeight;
        public int alignedAndOrdered;
        public float fixLength;
        public float fixWidth;
        public float topMarginLength;
        public float topMarginWidth;
        public float bottomMarginLength;
        public float bottomMarginWidth;
    }

    [Serializable]
    public struct RearInfo
    {
        public int top;
        public int left;
        public int width;
        public int height;
    };
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    struct ContainerInfo
    {
        //箱体尺寸
        public float length;
        public float width;
        public float height;

        //图像坐标RGB和深度图
        public int centerRGBX;
        public int centerRGBY;
        public int centerDepthX;
        public int centerDepthY;

        //超高标志
        [MarshalAs(UnmanagedType.I1)]
        public bool highFlag;

        //积分体积%
        public float volume;

        public float timeout;
        //有效点位数量
        public int highCheckPoints;
    }


    public class ResultVolume {

        //箱体尺寸
        public float length;
        public float width;
        public float height;

        //超高标志
        public bool highFlag;

        //积分体积%
        public float volume;
        //积分体积%
        public float timeout;

        //有效点位数量
        public int highCheckPoints;

    }
    public class ResultVolumeUpload
    {

        //箱体尺寸
        public float length;
        public float width;
        public float height;

        //超高标志
        public bool highFlag;

        //积分体积%
        public float volume;

        //有效点位数量
        public int highCheckPoints;

        public String cameraSerial;

        public String operationPointCode;

        public String errorCode;

    }

    public class SieansVolumeSDK 
    {
        //状态回调
        public delegate void StateReceiveHandler(bool connected,object objValue);
        public event StateReceiveHandler StateReceived;
        //扫码数据回调
        public delegate void DataInterpretHandler(int type, object objData);
        public event DataInterpretHandler DataInterpreted;

        /// <summary>发布 SDK 数据；没有订阅者时主动释放图像回调的 Bitmap。</summary>
        protected void OnDataInterpreted(int type, object objData)
        {
            DataInterpretHandler handler = DataInterpreted;
            if (handler != null)
            {
                handler(type, objData);
            }
            else if (type == 1 || type == 2)
            {
                Bitmap bitmap = objData as Bitmap;
                if (bitmap != null)
                {
                    bitmap.Dispose();
                }
            }
        }

        /// <summary>发布 SDK 连接状态。</summary>
        protected void OnStateReceived(bool connected,object objData)
        {
            StateReceiveHandler handler = StateReceived;
            if (handler != null)
            {
                handler(connected,objData);
            }
        }

        //应用回调事件 
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void AppEvent_Cb(int id, string message);
        //图像回调事件 
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public unsafe delegate void App_Cb(byte* image, int imagelength);
        //图像回调事件 
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public unsafe delegate void AppPm_Cb(IntPtr buf);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppInit", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppInit(IntPtr buf);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppDeinit", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppDeinit();
        
        [DllImport("VolumeSDK.dll", EntryPoint = "AppModuleEnable", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppModuleEnable(I_SIEANS_LIST propId, App_Cb DataCallBack);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppDataModuleEnable", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppDataModuleEnable(I_SIEANS_LIST propId, AppPm_Cb DataCallBack);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppSetEventCallback", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppSetEventCallback(AppEvent_Cb DataCallBack);
        
        [DllImport("VolumeSDK.dll", EntryPoint = "AppGetLoop", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppGetLoop(bool SetBackGround, bool GetHeightGround, int mode);
        [DllImport("VolumeSDK.dll", EntryPoint = "AppStart", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppStart();
        [DllImport("VolumeSDK.dll", EntryPoint = "AppStop", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppStop();
        [DllImport("VolumeSDK.dll", EntryPoint = "AppCalcOnce", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppCalcOnce();

        [DllImport("VolumeSDK.dll", EntryPoint = "AppReadProperty", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppReadProperty(I_SIEANS_LIST propId, IntPtr buf, int buflen);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppWriteProperty", CallingConvention = CallingConvention.Cdecl)]
        public static extern int AppWriteProperty(I_SIEANS_LIST propId, IntPtr buf, int buflen);
        
        App_Cb tYColor_Cb = null;
        App_Cb tYDepth_Cb = null;
        AppEvent_Cb tYEvent_Cb = null;
        AppPm_Cb tYPm_Cb = null;
        private readonly object lifecycleLock = new object();
        private bool deinitialized;

        /// <summary>加载 SDK 配置并准备托管状态，不在构造阶段启动相机线程。</summary>
        public SieansVolumeSDK()
        {
            setting = LoadConfigure();
        }


        /// <summary>从 INI 加载 SDK 参数；缺失或损坏的键使用已确认的默认值。</summary>
        public Setting LoadConfigure()
        {
            String filePath = @"./Config/volume.ini";
            IniUtility ini = new IniUtility(filePath);

            setting.backDistanceThreshold = 5.0f;
            setting.backMaxIterations = 1000;
            setting.heightFilter = 10.0f;
            setting.heightAlarmCount = 100;
            setting.volSize = 2;
            setting.outlierRemovalRadiusSearch = 10.0f;
            setting.outlierRemovalMinNeighborsInRadius = 50;
            setting.checkROILength = 0.75f;
            setting.checkROIWidth = 0.8f;
            setting.filterHeightUpper = 30.0f;
            setting.filterHeightDown = 30.0f;
            setting.cantainrHeight = 270.0f;
            setting.cantainrLength = 560.0f;
            setting.cantainrWidth = 355.0f;
            setting.alignedAndOrdered = 0;
            setting.fixLength = 0.0f;
            setting.fixWidth = 0.0f;
            setting.topMarginLength = 40.0f;
            setting.topMarginWidth = 20.0f;
            setting.bottomMarginLength = 75.0f;
            setting.bottomMarginWidth = 55.0f;

            if (File.Exists(filePath))
            {
                setting.backDistanceThreshold = ReadFloat(ini, "Param", "backDistanceThreshold", setting.backDistanceThreshold);
                setting.backMaxIterations = ReadInt(ini, "Param", "backMaxIterations", setting.backMaxIterations);
                setting.heightFilter = ReadFloat(ini, "Param", "heightFilter", setting.heightFilter);
                setting.heightAlarmCount = ReadInt(ini, "Param", "heightAlarmCount", setting.heightAlarmCount);
                setting.volSize = ReadInt(ini, "Param", "volSize", setting.volSize);
                setting.outlierRemovalRadiusSearch = ReadFloat(ini, "Param", "outlierRemovalRadiusSearch", setting.outlierRemovalRadiusSearch);
                setting.outlierRemovalMinNeighborsInRadius = ReadInt(ini, "Param", "outlierRemovalMinNeighborsInRadius", setting.outlierRemovalMinNeighborsInRadius);
                setting.checkROILength = ReadFloat(ini, "Param", "checkROILength", setting.checkROILength);
                setting.checkROIWidth = ReadFloat(ini, "Param", "checkROIWidth", setting.checkROIWidth);
                setting.filterHeightUpper = ReadFloat(ini, "Param", "filterHeightUpper", setting.filterHeightUpper);
                setting.filterHeightDown = ReadFloat(ini, "Param", "filterHeightDown", setting.filterHeightDown);
                setting.cantainrHeight = ReadFloat(ini, "Param", "cantainrHeight", setting.cantainrHeight);
                setting.cantainrLength = ReadFloat(ini, "Param", "cantainrLength", setting.cantainrLength);
                setting.cantainrWidth = ReadFloat(ini, "Param", "cantainrWidth", setting.cantainrWidth);
                setting.alignedAndOrdered = ReadInt(ini, "Param", "alignedAndOrdered", setting.alignedAndOrdered);
                setting.fixLength = ReadFloat(ini, "Param", "fixLength", setting.fixLength);
                setting.fixWidth = ReadFloat(ini, "Param", "fixWidth", setting.fixWidth);
                setting.topMarginLength = ReadFloat(ini, "Param", "topMarginLength", 40.0f);
                setting.topMarginWidth = ReadFloat(ini, "Param", "topMarginWidth", 20.0f);
                setting.bottomMarginLength = ReadFloat(ini, "Param", "bottomMarginLength", 75.0f);
                setting.bottomMarginWidth = ReadFloat(ini, "Param", "bottomMarginWidth", 55.0f);

                rearInfoBack.left = ReadInt(ini, "BackROI", "left", 0);
                rearInfoBack.top = ReadInt(ini, "BackROI", "top", 0);
                rearInfoBack.width = ReadInt(ini, "BackROI", "width", 0);
                rearInfoBack.height = ReadInt(ini, "BackROI", "height", 0);
                rearInfoSafe.left = ReadInt(ini, "SafeROI", "left", 0);
                rearInfoSafe.top = ReadInt(ini, "SafeROI", "top", 0);
                rearInfoSafe.width = ReadInt(ini, "SafeROI", "width", 0);
                rearInfoSafe.height = ReadInt(ini, "SafeROI", "height", 0);
            }

            SaveConfigure();
            return setting;
        }

        /// <summary>读取浮点配置，依次兼容当前区域格式和 INI 常用的不变区域格式。</summary>
        private static float ReadFloat(IniUtility ini, string section, string key, float defaultValue)
        {
            string text = ini.ReadValue(section, key);
            float value;
            NumberStyles styles = NumberStyles.Float | NumberStyles.AllowThousands;
            if ((float.TryParse(text, styles, CultureInfo.CurrentCulture, out value)
                || float.TryParse(text, styles, CultureInfo.InvariantCulture, out value))
                && !float.IsNaN(value)
                && !float.IsInfinity(value))
            {
                return value;
            }

            return defaultValue;
        }

        /// <summary>读取整数配置，解析失败时保留调用方给出的默认值。</summary>
        private static int ReadInt(IniUtility ini, string section, string key, int defaultValue)
        {
            string text = ini.ReadValue(section, key);
            int value;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value)
                || int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            {
                return value;
            }

            return defaultValue;
        }
        /// <summary>将当前 SDK 参数写回 INI 配置文件。</summary>
        public void SaveConfigure()
        {

            String filePath = @"./Config/volume.ini";
            IniUtility ini = new IniUtility(filePath);

            ini.WriteValue("Param", "backDistanceThreshold", setting.backDistanceThreshold+"");
            ini.WriteValue("Param", "backMaxIterations", setting.backMaxIterations + "");
            ini.WriteValue("Param", "heightFilter", setting.heightFilter + "");
            ini.WriteValue("Param", "heightAlarmCount", setting.heightAlarmCount + "");
            ini.WriteValue("Param", "volSize", setting.volSize + "");
            ini.WriteValue("Param", "outlierRemovalRadiusSearch", setting.outlierRemovalRadiusSearch + "");
            ini.WriteValue("Param", "outlierRemovalMinNeighborsInRadius", setting.outlierRemovalMinNeighborsInRadius + "");
            ini.WriteValue("Param", "checkROILength", setting.checkROILength + "");
            ini.WriteValue("Param", "checkROIWidth", setting.checkROIWidth + "");
            ini.WriteValue("Param", "filterHeightUpper", setting.filterHeightUpper + "");
            ini.WriteValue("Param", "filterHeightDown", setting.filterHeightDown + "");
            ini.WriteValue("Param", "cantainrHeight", setting.cantainrHeight + "");
            ini.WriteValue("Param", "cantainrLength", setting.cantainrLength + "");
            ini.WriteValue("Param", "cantainrWidth", setting.cantainrWidth + "");
            ini.WriteValue("Param", "alignedAndOrdered", setting.alignedAndOrdered + "");
            ini.WriteValue("Param", "fixLength", setting.fixLength + "");
            ini.WriteValue("Param", "fixWidth", setting.fixWidth + "");
            ini.WriteValue("Param", "topMarginLength", setting.topMarginLength.ToString(CultureInfo.InvariantCulture));
            ini.WriteValue("Param", "topMarginWidth", setting.topMarginWidth.ToString(CultureInfo.InvariantCulture));
            ini.WriteValue("Param", "bottomMarginLength", setting.bottomMarginLength.ToString(CultureInfo.InvariantCulture));
            ini.WriteValue("Param", "bottomMarginWidth", setting.bottomMarginWidth.ToString(CultureInfo.InvariantCulture));



        }

        /// <summary>切换下一轮测量请求标志。</summary>
        public bool Cal(int type)
        {
            getpacknext = !getpacknext;
            return true;
        }

        private Thread thstartvol;

        /// <summary>启动唯一的 SDK 轮询线程；已有线程运行时不重复创建。</summary>
        public bool ConnectCamera(object objData)
        {
            lock (lifecycleLock)
            {
                if (deinitialized)
                {
                    return false;
                }

                if (thstartvol != null && thstartvol.IsAlive)
                {
                    return true;
                }

                getVol_flag = true;
                thstartvol = new Thread(new ThreadStart(DisplayVol));
                thstartvol.IsBackground = true;
                thstartvol.Start();
                return true;
            }
        }
        public Setting setting = new Setting();

        /// <summary>注册原生回调、初始化 SDK，并在后台轮询测量数据直至停止。</summary>
        private unsafe void DisplayVol()
        {
            //注册回调函数
            tYEvent_Cb = new AppEvent_Cb(Event_Cb);

            tYColor_Cb = new App_Cb(Color_Cb);
            tYDepth_Cb = new App_Cb(Depth_Cb);
            tYPm_Cb = new AppPm_Cb(Pm_Cb);
            AppModuleEnable(I_SIEANS_LIST.I_PROPERTY_bool_GRAB_DEPTH, tYDepth_Cb);
            AppModuleEnable(I_SIEANS_LIST.I_PROPERTY_bool_GRAB_COLOR, tYColor_Cb);
            AppDataModuleEnable(I_SIEANS_LIST.I_PROPERTY_bool_GRAB_PM, tYPm_Cb);
            AppSetEventCallback(tYEvent_Cb);

            int nsizecheckedinfo = Marshal.SizeOf(setting);
            IntPtr intptrcheckedinfo = Marshal.AllocHGlobal(nsizecheckedinfo);
            try
            {
                Marshal.StructureToPtr(setting, intptrcheckedinfo, false);
                AppInit(intptrcheckedinfo);
            }
            finally
            {
                Marshal.FreeHGlobal(intptrcheckedinfo);
            }

            WriteParam("safe", rearInfoSafe);
            WriteParam("back", rearInfoBack);

            try
            {
                while (getVol_flag)
                {
                    int nret = AppStart();
                    if (nret == 0)
                    {
                        while (getVol_flag)
                        {
                            getpack = getpacknext;
                            AppGetLoop(setback, getpack, 0);
                            if (setback)
                            {
                                setback = false;
                            }
                            Thread.Sleep(100);
                        }
                    }
                    else
                    {
                        // 使用短暂重试间隔，确保 Stop/DeConnectCamera 能在 Join 超时内结束线程。
                        Thread.Sleep(250);
                    }
                }
            }
            finally
            {
                lock (lifecycleLock)
                {
                    if (ReferenceEquals(thstartvol, Thread.CurrentThread))
                    {
                        thstartvol = null;
                    }
                }
            }
        }

        /// <summary>将 SDK 的 44 字节测量结构转换为托管结果并发布。</summary>
        private void Pm_Cb(IntPtr buf)
        {
            try
            {
                ContainerInfo containerInfo = (ContainerInfo)Marshal.PtrToStructure(buf, typeof(ContainerInfo));
                ResultVolume resultVolume = new ResultVolume();
                resultVolume.length = containerInfo.length;
                resultVolume.width = containerInfo.width;
                resultVolume.height = containerInfo.height; 
                resultVolume.highFlag = containerInfo.highFlag;
                resultVolume.volume = containerInfo.volume;
                resultVolume.highCheckPoints = containerInfo.highCheckPoints;
                resultVolume.timeout = containerInfo.timeout;
                
                OnDataInterpreted(0, resultVolume);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("解析量方数据失败: " + ex);
            }
        }

        /// <summary>处理 SDK 状态事件，并将设备状态或错误转发给界面。</summary>
        private void Event_Cb(int id, string message)
        {
            if (id == 0)
            {
                if (message == "CAMERA_OPEN_SUCCESS")
                {
                    OnStateReceived(true, "");
                    setback = true;
                }
                else if (message == "Ready")
                {
                    setback = false;
                    getpacknext = true;
                }
            }
            else  if(id==5000){
                string[] fixxxx = message.Trim().Split(',');
                setting.fixLength = Convert.ToSingle(fixxxx[0]);
                setting.fixWidth = Convert.ToSingle(fixxxx[1]);
                SaveConfigure();
            }
            if (id < 0)
                id = 999;
            OnDataInterpreted(id, message);
        }

        private volatile bool getVol_flag = true;
        private volatile bool setback = true;
        private volatile bool getpack;
        private volatile bool getpacknext;

        /// <summary>复制并解码彩色图缓冲区；发布后的 Bitmap 由界面接管并释放。</summary>
        private unsafe void Color_Cb(byte* imagebuf, int imagelength)
        {
            if (imagebuf == null || imagelength <= 0)
            {
                return;
            }

            try
            {
                byte[] buffer = new byte[imagelength];
                Marshal.Copy((IntPtr)imagebuf, buffer, 0, imagelength);
                using (var ms = new MemoryStream(buffer, 0, imagelength))
                using (var img = Image.FromStream(ms))
                {
                    OnDataInterpreted(1, new Bitmap(img));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("解码彩色图失败: " + ex);
            }
        }

        /// <summary>复制并解码深度图缓冲区；发布后的 Bitmap 由界面接管并释放。</summary>
        private unsafe void Depth_Cb(byte* imagebuf, int imagelength)
        {
            if (imagebuf == null || imagelength <= 0)
            {
                return;
            }

            try
            {
                byte[] buffer = new byte[imagelength];
                Marshal.Copy((IntPtr)imagebuf, buffer, 0, imagelength);
                using (var ms = new MemoryStream(buffer, 0, imagelength))
                using (var img = Image.FromStream(ms))
                {
                    OnDataInterpreted(2, new Bitmap(img));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("解码深度图失败: " + ex);
            }
        }

        /// <summary>停止轮询线程后再停止 SDK，避免原生调用与关闭过程并发。</summary>
        public bool DeConnectCamera(object objData)
        {
            return StopSdk();
        }

        public  bool Install()
        {
            return true;
        }

        public  bool ReadParam(object objDataType, out object objData)
        {
            objData = "";
            return true;
        }

        public  bool ResetBG()
        {
            setback = true;
            getpack = false;
            return true;
        }

        public bool Restart()
        {
            return true;
        }

        /// <summary>停止轮询线程后再停止 SDK。</summary>
        public bool Stop()
        {
            return StopSdk();
        }

        /// <summary>在应用退出时释放 SDK 全局资源；重复调用不会再次反初始化。</summary>
        public void Deinit()
        {
            lock (lifecycleLock)
            {
                if (deinitialized)
                {
                    return;
                }

                deinitialized = true;
            }

            try
            {
                AppDeinit();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SDK 反初始化失败: " + ex);
            }
        }

        /// <summary>通知后台轮询退出，等待最多两秒，然后调用原生停止函数。</summary>
        private bool StopSdk()
        {
            getVol_flag = false;
            Thread worker;
            lock (lifecycleLock)
            {
                worker = thstartvol;
            }

            if (worker != null && worker.IsAlive && !ReferenceEquals(worker, Thread.CurrentThread))
            {
                worker.Join(2000);
            }

            try
            {
                AppStop();
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("停止 SDK 失败: " + ex);
                return false;
            }
        }
        RearInfo rearInfoBack;
        RearInfo rearInfoSafe;

        /// <summary>将运行参数或 ROI 结构写入 SDK；临时非托管内存始终由本方法释放。</summary>
        public bool WriteParam(object objDataType, object objData)
        {
            string result = objDataType.ToString();
            if (result == "wufw")
            {
            }
            else if (result == "setting")
            {
                getpack = false;
                setback = false;
                int nsize = Marshal.SizeOf(setting);
                IntPtr intcomptr = Marshal.AllocHGlobal(nsize);
                try
                {
                    Marshal.StructureToPtr(setting, intcomptr, false);
                    AppWriteProperty(I_SIEANS_LIST.I_PROPERTY_int_ALL_SETTING, intcomptr, nsize);
                }
                finally
                {
                    Marshal.FreeHGlobal(intcomptr);
                }
            }
            else
            {
                getpack = false;
                setback = false;
                RearInfo rearInfo = (RearInfo)objData;
                int nsizecheckedinfo = Marshal.SizeOf(rearInfo);
                IntPtr intptrcheckedinfo = Marshal.AllocHGlobal(nsizecheckedinfo);
                try
                {
                    Marshal.StructureToPtr(rearInfo, intptrcheckedinfo, false);
                    switch (result)
                    {
                        case "back":
                            rearInfoBack = rearInfo;
                            AppWriteProperty(I_SIEANS_LIST.I_PROPERTY_int_BACK_GROUND_AREA, intptrcheckedinfo, nsizecheckedinfo);
                            break;
                        case "safe":
                            rearInfoSafe = rearInfo;
                            AppWriteProperty(I_SIEANS_LIST.I_PROPERTY_int_SAFE_GROUND_AREA, intptrcheckedinfo, nsizecheckedinfo);
                            break;
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(intptrcheckedinfo);
                }
            }
            return true;
        }
    }
}
