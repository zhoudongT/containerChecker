using ContainerMeasurementSystem.Properties;
using SieansCommon;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Formatters.Binary;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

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
    public struct Setting {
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
    };

    [Serializable]
    public struct RearInfo
    {
        public int top;
        public int left;
        public int width;
        public int height;
    };
    [Serializable]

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
        public bool highFlag;

        //积分体积%
        public float volume;

        public float timeout;
        //有效点位数量
        public int highCheckPoints;

        //预留16分格测量数据
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public float[] volumeDetail;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public bool[] highFlagDetail;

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

        protected void OnDataInterpreted(int type, object objData)
        {
            if (DataInterpreted != null)
            {
                DataInterpreted(type, objData);
            }
        }
        protected void OnStateReceived(bool connected,object objData)
        {
            if (StateReceived != null)
            {
                StateReceived(connected,objData);
            }
        }

        //应用回调事件 
        public delegate void AppEvent_Cb(int id, string message);
        //图像回调事件 
        public unsafe delegate void App_Cb(byte* image, long imagelength);
        //图像回调事件 
        public unsafe delegate void AppPm_Cb(IntPtr buf);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppInit")]
        public static extern int AppInit(IntPtr buf);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppDeinit")]
        public static extern int AppDeinit();
        
        [DllImport("VolumeSDK.dll", EntryPoint = "AppModuleEnable")]
        public static extern int AppModuleEnable(I_SIEANS_LIST propId, App_Cb DataCallBack);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppDataModuleEnable")]
        public static extern int AppDataModuleEnable(I_SIEANS_LIST propId, AppPm_Cb DataCallBack);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppSetEventCallback")]
        public static extern int AppSetEventCallback(AppEvent_Cb DataCallBack);
        
        [DllImport("VolumeSDK.dll", EntryPoint = "AppGetLoop", CallingConvention = CallingConvention.StdCall)]
        public static extern int AppGetLoop(bool SetBackGround, bool GetHeightGround, int mode);
        [DllImport("VolumeSDK.dll", EntryPoint = "AppStart", CallingConvention = CallingConvention.StdCall)]
        public static extern int AppStart();
        [DllImport("VolumeSDK.dll", EntryPoint = "AppStop", CallingConvention = CallingConvention.StdCall)]
        public static extern int AppStop();
        [DllImport("VolumeSDK.dll", EntryPoint = "AppCalcOnce", CallingConvention = CallingConvention.StdCall)]
        public static extern int AppCalcOnce();

        [DllImport("VolumeSDK.dll", EntryPoint = "AppReadProperty", CallingConvention = CallingConvention.StdCall)]
        public static extern int AppReadProperty(I_SIEANS_LIST propId, IntPtr buf, int buflen);

        [DllImport("VolumeSDK.dll", EntryPoint = "AppWriteProperty", CallingConvention = CallingConvention.StdCall)]
        public static extern int AppWriteProperty(I_SIEANS_LIST propId, IntPtr buf, int buflen);
        
        App_Cb tYColor_Cb = null;
        App_Cb tYDepth_Cb = null;
        AppEvent_Cb tYEvent_Cb = null;
        AppPm_Cb tYPm_Cb = null;
        IntPtr datacontent = IntPtr.Zero;
        public SieansVolumeSDK()
        {
            imagecolor = new byte[640 * 480 * 3];
            depthcolor = new byte[640 * 480 * 3];
            setting = LoadConfigure();
           
        }


        public Setting LoadConfigure() { 
            
            String filePath = @"./Config/volume.ini";
            IniUtility ini = new IniUtility(filePath);
            // 写入值
            if (File.Exists(filePath))
            {
                setting.backDistanceThreshold = float.Parse(ini.ReadValue("Param", "backDistanceThreshold"));
                setting.backMaxIterations = int.Parse(ini.ReadValue("Param", "backMaxIterations"));
                //底部滤波
                setting.heightFilter =  float.Parse(ini.ReadValue("Param", "heightFilter"));
                setting.heightAlarmCount = int.Parse(ini.ReadValue("Param", "heightAlarmCount"));
                //体素滤波
                setting.volSize = int.Parse(ini.ReadValue("Param", "volSize"));
                //半径滤波
                setting.outlierRemovalRadiusSearch = float.Parse(ini.ReadValue("Param", "outlierRemovalRadiusSearch"));
                setting.outlierRemovalMinNeighborsInRadius = int.Parse(ini.ReadValue("Param", "outlierRemovalMinNeighborsInRadius"));

                //检测区域百分比长和宽
                setting.checkROILength = float.Parse(ini.ReadValue("Param", "checkROILength"));
                setting.checkROIWidth = float.Parse(ini.ReadValue("Param", "checkROIWidth"));

                //截取箱子边沿
                setting.filterHeightUpper = float.Parse(ini.ReadValue("Param", "filterHeightUpper"));
                setting.filterHeightDown = float.Parse(ini.ReadValue("Param", "filterHeightDown"));
                //箱高
                setting.cantainrHeight = float.Parse(ini.ReadValue("Param", "cantainrHeight"));
                setting.cantainrLength = float.Parse(ini.ReadValue("Param", "cantainrLength"));
                setting.cantainrWidth = float.Parse(ini.ReadValue("Param", "cantainrWidth"));
                setting.alignedAndOrdered = int.Parse(ini.ReadValue("Param", "alignedAndOrdered"));
                setting.fixLength = float.Parse(ini.ReadValue("Param", "fixLength"));
                setting.fixWidth = float.Parse(ini.ReadValue("Param", "fixWidth"));

                try
                {
                    rearInfoBack.left = int.Parse(ini.ReadValue("BackROI", "left"));
                    rearInfoBack.top = int.Parse(ini.ReadValue("BackROI", "top"));
                    rearInfoBack.width = int.Parse(ini.ReadValue("BackROI", "width"));
                    rearInfoBack.height = int.Parse(ini.ReadValue("BackROI", "height"));

                    rearInfoSafe.left = int.Parse(ini.ReadValue("SafeROI", "left"));
                    rearInfoSafe.top = int.Parse(ini.ReadValue("SafeROI", "top"));
                    rearInfoSafe.width = int.Parse(ini.ReadValue("SafeROI", "width"));
                    rearInfoSafe.height = int.Parse(ini.ReadValue("SafeROI", "height"));
                }  catch { 
                
                }
            } else {

                setting.backDistanceThreshold = 5;
                setting.backMaxIterations = 1000;
                //底部滤波
                setting.heightFilter = 10.00f;
                //底部滤波
                setting.heightAlarmCount = 100;
                //体素滤波
                setting.volSize = 2;
                //半径滤波
                setting.outlierRemovalRadiusSearch = 10;
                setting.outlierRemovalMinNeighborsInRadius = 50;

                //检测区域百分比长和宽
                setting.checkROILength = 0.75f;
                setting.checkROIWidth = 0.8f;

                //截取箱子边沿
                setting.filterHeightUpper = 30.0f;
                setting.filterHeightDown = 30.0f;
                //箱高
                setting.cantainrHeight = 270.0f;
                setting.cantainrLength = 560.0f;
                setting.cantainrWidth = 355.0f;
                setting.alignedAndOrdered = 0;
                setting.fixLength = 0.0f;
                setting.fixWidth = 0.0f;

            }
            SaveConfigure();
            return setting;
        }
        public void SaveConfigure() {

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



        }

        public bool Cal(int type)
        {
            getpacknext = !getpacknext;
            return true;
        }

        Thread thstartvol = null;
        public bool ConnectCamera(object objData)
        {
            thstartvol = new Thread(new ThreadStart(DisplayVol));
            thstartvol.IsBackground = true;
            thstartvol.Start();
            return true;
        }
        public Setting setting = new Setting();



        private unsafe void DisplayVol()
        {
            GC.Collect();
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
            Marshal.StructureToPtr(setting, intptrcheckedinfo, true);
            AppInit(intptrcheckedinfo);

            Marshal.FreeHGlobal(intptrcheckedinfo);

            WriteParam("safe", rearInfoSafe);
            WriteParam("back", rearInfoBack);
        labelxxx:
            int nret = AppStart();
            
            if (nret == 0)
            {
                while (getVol_flag)
                {
                    getpack = getpacknext;
                    nret = AppGetLoop(setback, getpack, 0);
                    if (setback)
                        setback = false;
                    Thread.Sleep(100);
                }
            }
            else
            {
                Thread.Sleep(3000);
                goto labelxxx;
            }
        }
        bool cangetvol = false;
       
        private void Pm_Cb(IntPtr buf)
        {
            try
            {
                GC.Collect();
                //getpack = false;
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
            catch(Exception err)
            {

            }
        }

        private void Event_Cb(int id, string message)
        {
            GC.Collect();
            if (id == 0)
            {
                if (message == "CAMERA_OPEN_SUCCESS")
                {
                    //setback = true;
                    //cangetvol = false;
                    OnStateReceived(true, "");
                    setback = true;
                    cangetvol = false;
                }
                else if (message == "Ready")
                {
                    setback = false;
                    getVol_flag = true;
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
        
        byte[] imagecolor = new byte[640 * 480 * 3];
        byte[] depthcolor = new byte[640 * 480 * 3];

        private bool getVol_flag = true;
        private bool stop_flag = false;
        private bool setback = true;
        private bool getpack = false;
        private bool getpacknext = false;
        private int gettype = 0;

        

        private unsafe void Color_Cb(byte* imagebuf,long imagelength)
        {
            try
            {
                GC.Collect();
                imagecolor = new byte[imagelength];
                for (int i = 0; i < imagelength; i++)
                {
                    imagecolor[i] = imagebuf[i];
                }
                OnDataInterpreted(1, Image.FromStream(new MemoryStream(imagecolor, 0, (int)imagelength)));
            }
            catch (Exception err)
            {

            }
        }
        private unsafe void Depth_Cb(byte* imagebuf, long imagelength)
        {
            try
            {
                GC.Collect();
                depthcolor = new byte[imagelength];
                for (int i = 0; i < imagelength; i++)
                {
                    depthcolor[i] = imagebuf[i];
                }
                OnDataInterpreted(2, Image.FromStream(new MemoryStream(depthcolor, 0, (int)imagelength)));
            }
            catch (Exception err)
            {

            }
        }
        
        public  bool DeConnectCamera(object objData)
        {
            getVol_flag = false;
            AppStop();
            return true;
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

        public bool Stop()
        {
            AppStop();
            return true;
        }
        RearInfo rearInfoBack;
        RearInfo rearInfoSafe;
        public bool WriteParam(object objDataType, object objData)
        {
            
            string result = objDataType.ToString();
            if (result == "wufw")
            {
            }
            else if (result == "setting")
            {
                cangetvol = false;
                getpack = false;
                setback = false;
                int nsize = Marshal.SizeOf(setting);
                IntPtr intcomptr = Marshal.AllocHGlobal(nsize);
                Marshal.StructureToPtr(setting, intcomptr, true);
                try
                {
                    AppInit(intcomptr);
                    Marshal.FreeHGlobal(intcomptr);
                    stop_flag = false;
                } catch { 
                
                }
            }
            else
            {
                cangetvol = false;
                getpack = false;
                setback = false;
                RearInfo rearInfo = (RearInfo)objData;
                int nsizecheckedinfo = Marshal.SizeOf(rearInfo);
                IntPtr intptrcheckedinfo = Marshal.AllocHGlobal(nsizecheckedinfo);
                Marshal.StructureToPtr(rearInfo, intptrcheckedinfo, true);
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
                Marshal.FreeHGlobal(intptrcheckedinfo);
            }
            return true;
        }
    }
}
