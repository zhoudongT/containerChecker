using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System;
using System.Runtime.InteropServices;

namespace SieansCommon
{

    public class DisplaySettings
    {
        #region Win32 API 声明
        [DllImport("user32.dll")]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        [DllImport("user32.dll")]
        private static extern int ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmDeviceName;
            public short dmSpecVersion;
            public short dmDriverVersion;
            public short dmSize;
            public short dmDriverExtra;
            public int dmFields;
            public short dmOrientation;
            public short dmPaperSize;
            public short dmPaperLength;
            public short dmPaperWidth;
            public short dmScale;
            public short dmCopies;
            public short dmDefaultSource;
            public short dmPrintQuality;
            public POINTL dmPosition;
            public int dmDisplayOrientation;
            public int dmDisplayFixedOutput;
            public short dmColor;
            public short dmDuplex;
            public short dmYResolution;
            public short dmTTOption;
            public short dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel;
            public int dmPelsWidth;
            public int dmPelsHeight;
            public int dmDisplayFlags;
            public int dmDisplayFrequency;
            public int dmICMMethod;
            public int dmICMIntent;
            public int dmMediaType;
            public int dmDitherType;
            public int dmReserved1;
            public int dmReserved2;
            public int dmPanningWidth;
            public int dmPanningHeight;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINTL
        {
            public int x;
            public int y;
        }

        private const int ENUM_CURRENT_SETTINGS = -1;
        private const int ENUM_REGISTRY_SETTINGS = -2;
        private const int CDS_UPDATEREGISTRY = 0x01;
        private const int CDS_TEST = 0x02;
        private const int DM_PELSWIDTH = 0x00080000;
        private const int DM_PELSHEIGHT = 0x00100000;
        private const int DM_DISPLAYFREQUENCY = 0x00400000;
        private const int DM_DISPLAYORIENTATION = 0x00000080;
        private const int DISP_CHANGE_SUCCESSFUL = 0;
        private const int DISP_CHANGE_RESTART = 1;
        #endregion

        #region 公共方法
        /// <summary>
        /// 获取当前显示设置
        /// </summary>
        public static DisplayInfo GetCurrentSettings(string deviceName = null)
        {
            DEVMODE devMode = CreateDevMode();
            if (!EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref devMode))
                throw new Exception("Fail Get Screen");

            return new DisplayInfo
            {
                DeviceName = devMode.dmDeviceName,
                Width = devMode.dmPelsWidth,
                Height = devMode.dmPelsHeight,
                Frequency = devMode.dmDisplayFrequency,
                Orientation = (DisplayOrientation)devMode.dmDisplayOrientation
            };
        }

        /// <summary>
        /// 修改显示设置
        /// </summary>
        public static DisplayChangeResult ApplySettings(DisplayInfo newSettings, bool persist = true)
        {
            DEVMODE devMode = CreateDevMode();
            devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY | DM_DISPLAYORIENTATION;
            devMode.dmPelsWidth = newSettings.Width;
            devMode.dmPelsHeight = newSettings.Height;
            devMode.dmDisplayFrequency = newSettings.Frequency;
            devMode.dmDisplayOrientation = (int)newSettings.Orientation;

            uint flags = (uint)(persist ? CDS_UPDATEREGISTRY : 0);
            int result = ChangeDisplaySettingsEx(newSettings.DeviceName,
                ref devMode,
                IntPtr.Zero,
                flags,
                IntPtr.Zero);

            return (DisplayChangeResult)result;
        }
        #endregion

        #region 辅助类
        public class DisplayInfo
        {
            public string DeviceName { get; set; }
            public int Width { get; set; }
            public int Height { get; set; }
            public int Frequency { get; set; }
            public DisplayOrientation Orientation { get; set; }
        }

        public enum DisplayOrientation
        {
            Landscape = 0,
            Portrait = 1,
            LandscapeFlipped = 2,
            PortraitFlipped = 3
        }

        public enum DisplayChangeResult
        {
            Successful = 0,
            RestartRequired = 1,
            Failed = -1,
            BadMode = -2,
            NotUpdated = -3,
            BadFlags = -4,
            BadParam = -5,
            BadDualView = -6
        }

        private static DEVMODE CreateDevMode()
        {
            return new DEVMODE
            {
                dmSize = (short)Marshal.SizeOf(typeof(DEVMODE))
            };
        }
        #endregion
    }
}
