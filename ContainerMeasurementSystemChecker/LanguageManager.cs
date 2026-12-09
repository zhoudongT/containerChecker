using SieansCommon;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;

/// <summary>管理应用内置双语文本、可选 JSON 覆盖以及语言配置持久化。</summary>
public static class LanguageManager
{
    private const string ChineseLanguageCode = "zh-CN";
    private const string EnglishLanguageCode = "en-US";
    private const string LanguageConfigPath = @"./Config/config.ini";
    private static Dictionary<string, string> _languageDict = CreateBuiltInDictionary(ChineseLanguageCode);

    public static string nowLanguage = ChineseLanguageCode;

    /// <summary>获取当前是否使用英文界面。</summary>
    public static bool IsEnglish
    {
        get
        {
            return string.Equals(nowLanguage, EnglishLanguageCode, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>从 config.ini 读取已保存语言；缺失或无效时使用简体中文。</summary>
    public static void LoadSavedLanguage()
    {
        IniUtility ini = new IniUtility(GetLanguageConfigPath());
        string savedLanguage = ini.ReadValue("App", "Language");
        ApplyLanguageDictionary(NormalizeLanguageCode(savedLanguage));
    }

    /// <summary>切换当前语言并把规范语言代码写入 config.ini。</summary>
    public static void SetLanguage(string langCode)
    {
        string normalizedCode = NormalizeLanguageCode(langCode);
        ApplyLanguageDictionary(normalizedCode);

        IniUtility ini = new IniUtility(GetLanguageConfigPath());
        ini.WriteValue("App", "Language", normalizedCode);
    }

    /// <summary>在简体中文和英文之间切换，并持久化新选择。</summary>
    public static void ToggleLanguage()
    {
        SetLanguage(IsEnglish ? ChineseLanguageCode : EnglishLanguageCode);
    }

    /// <summary>兼容已有调用，加载指定语言并保存为当前选择。</summary>
    public static void LoadLanguage(string langCode)
    {
        SetLanguage(langCode);
    }

    /// <summary>按键读取当前语言文本；未知键原样返回，便于发现缺失翻译。</summary>
    public static string GetText(string key)
    {
        string value;
        return _languageDict.TryGetValue(key, out value) ? value : key;
    }

    /// <summary>按窗体作用域递归刷新纯 WinForms 控件和菜单文本。</summary>
    public static void ApplyLanguage(Form form)
    {
        string formName = form.Name;
        string title = GetScopedText(formName, formName, "Title");
        if (title != null)
        {
            form.Text = title;
        }

        foreach (Control control in form.Controls)
        {
            ApplyToControl(control, formName);
        }
    }

    /// <summary>将当前控件及其子控件替换为窗体作用域内的翻译。</summary>
    private static void ApplyToControl(Control control, string formName)
    {
        string translatedText = GetScopedText(formName, control.Name, "Text");
        if (translatedText != null)
        {
            control.Text = translatedText;
        }

        foreach (Control child in control.Controls)
        {
            ApplyToControl(child, formName);
        }

        MenuStrip menu = control as MenuStrip;
        if (menu != null)
        {
            ApplyToToolStripItems(menu.Items, formName);
        }
    }

    /// <summary>递归翻译菜单及其下拉项。</summary>
    private static void ApplyToToolStripItems(ToolStripItemCollection items, string formName)
    {
        foreach (ToolStripItem item in items)
        {
            string translatedText = GetScopedText(formName, item.Name, "Text");
            if (translatedText != null)
            {
                item.Text = translatedText;
            }

            ToolStripDropDownItem dropDownItem = item as ToolStripDropDownItem;
            if (dropDownItem != null && dropDownItem.HasDropDownItems)
            {
                ApplyToToolStripItems(dropDownItem.DropDownItems, formName);
            }
        }
    }

    /// <summary>优先读取窗体专用键，并兼容无窗体前缀的通用键。</summary>
    private static string GetScopedText(string formName, string controlName, string propertyName)
    {
        string scopedKey = formName + "." + controlName + "." + propertyName;
        string value;
        if (_languageDict.TryGetValue(scopedKey, out value))
        {
            return value;
        }

        string genericKey = controlName + "." + propertyName;
        return _languageDict.TryGetValue(genericKey, out value) ? value : null;
    }

    /// <summary>规范外部语言代码，仅允许应用支持的 zh-CN 与 en-US。</summary>
    private static string NormalizeLanguageCode(string langCode)
    {
        return string.Equals(langCode, EnglishLanguageCode, StringComparison.OrdinalIgnoreCase)
            ? EnglishLanguageCode
            : ChineseLanguageCode;
    }

    /// <summary>将相对配置位置解析为当前应用工作目录下的绝对路径。</summary>
    private static string GetLanguageConfigPath()
    {
        return Path.GetFullPath(LanguageConfigPath);
    }

    /// <summary>切换内置词典，并在存在时合并对应 Languages JSON 覆盖项。</summary>
    private static void ApplyLanguageDictionary(string langCode)
    {
        nowLanguage = langCode;
        Dictionary<string, string> mergedDictionary = CreateBuiltInDictionary(langCode);
        string filePath = Path.Combine(".", "Languages", langCode + ".json");

        if (File.Exists(filePath))
        {
            try
            {
                string json = File.ReadAllText(filePath);
                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    Dictionary<string, string> overrides =
                        serializer.Deserialize<Dictionary<string, string>>(json);
                if (overrides != null)
                {
                    foreach (KeyValuePair<string, string> entry in overrides)
                    {
                        mergedDictionary[entry.Key] = entry.Value;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("加载语言覆盖文件失败: " + ex);
            }
        }

        _languageDict = mergedDictionary;
    }

    /// <summary>创建覆盖三个窗体全部静态文案和动态校验文案的内置词典。</summary>
    private static Dictionary<string, string> CreateBuiltInDictionary(string langCode)
    {
        if (string.Equals(langCode, EnglishLanguageCode, StringComparison.OrdinalIgnoreCase))
        {
            return CreateEnglishDictionary();
        }

        return CreateChineseDictionary();
    }

    /// <summary>创建简体中文内置文案。</summary>
    private static Dictionary<string, string> CreateChineseDictionary()
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "FormStart.Title", "CMS" },
            { "FormStart.btnStart.Text", "开启采集" },
            { "FormStart.btnStop.Text", "停止采集" },
            { "FormStart.btn_setting.Text", "设置" },
            { "FormStart.lblAppTitle.Text", "容积超高视觉检测" },
            { "FormStart.btnRgb.Text", "彩色 RGB" },
            { "FormStart.btnDepth.Text", "深度 Depth" },
            { "FormStart.lblResultTitle.Text", "实时检测结果" },
            { "FormStart.lblVolumeTitle.Text", "当前容积" },
            { "FormStart.lblSizeTitle.Text", "实测尺寸" },
            { "FormStart.lblLatencyTitle.Text", "处理耗时" },
            { "FormStart.lblDeviceTitle.Text", "设备信息" },
            { "FormStart.lblSerialTitle.Text", "相机序列" },
            { "FormStart.lblSdkTitle.Text", "SDK 版本" },
            { "FormStart.lblStationTitle.Text", "工作台号" },
            { "FormStart.lblServerTitle.Text", "上报服务" },
            { "FormStart.divider3.Text", "相机信息" },
            { "FormStart.label1.Text", "相机序列" },
            { "FormStart.label2.Text", "软件版本" },
            { "FormStart.divider1.Text", "当前容积" },
            { "FormStart.divider2.Text", "状态" },
            { "FormStart.btnCheckSafe.Text", "检测区域" },
            { "FormStart.btnCheckBack.Text", "背景区域" },
            { "FormStart.btnCal.Text", "平面标定" },
            { "FormStart.btnGetVolume.Text", "触发" },
            { "Status.NoWarnings", "暂无警告" },
            { "Status.Ready", "就绪" },
            { "Status.CameraConnected", "相机已连接" },
            { "Status.MeasureSuccess", "测量成功" },
            { "FormStart.View.Rgb", "实时彩色画面" },
            { "FormStart.View.Depth", "深度点云画面" },
            { "FormStart.Server.Off", "未配置" },
            { "FormSet.Title", "系统设置" },
            { "FormSet.windowBar.Text", "常规设置" },
            { "FormSet.lblSettingsTitle.Text", "系统设置" },
            { "FormSet.lblGeneralTitle.Text", "设备与通信" },
            { "FormSet.lblAlgorithmTitle.Text", "3D 梯形框与点云算法" },
            { "FormSet.lblFrustumTitle.Text", "3D 梯形切边 (mm)" },
            { "FormSet.collapseItem1.Text", "常规设置" },
            { "FormSet.collapseItem2.Text", "算法设置" },
            { "FormSet.divider2.Text", "参数设置" },
            { "FormSet.label20.Text", "工作台" },
            { "FormSet.label7.Text", "服务器" },
            { "FormSet.label1.Text", "箱规mm" },
            { "FormSet.label6.Text", "过滤高度（mm）" },
            { "FormSet.label4.Text", "体素滤波（mm）" },
            { "FormSet.label2.Text", "半径滤波（mm）" },
            { "FormSet.label3.Text", "可用容积-长 (%)" },
            { "FormSet.label5.Text", "上下采样（mm）" },
            { "FormSet.labelTopTrim.Text", "顶面切边（mm）" },
            { "FormSet.labelTopMarginLength.Text", "顶面长轴" },
            { "FormSet.labelTopMarginWidth.Text", "顶面短轴" },
            { "FormSet.labelBottomTrim.Text", "底面切边（mm）" },
            { "FormSet.labelBottomMarginLength.Text", "底面长轴" },
            { "FormSet.labelBottomMarginWidth.Text", "底面短轴" },
            { "FormSet.label11.Text", "深度图对齐" },
            { "FormSet.lblLength.Text", "长 / L" },
            { "FormSet.lblWidth.Text", "宽 / W" },
            { "FormSet.lblHeight.Text", "高 / H" },
            { "FormSet.lblRoiWidth.Text", "可用容积-宽 (%)" },
            { "FormSet.lblUpper.Text", "上采样 (mm)" },
            { "FormSet.lblDown.Text", "下采样 (mm)" },
            { "FormSet.btnCancel.Text", "取消" },
            { "FormSet.btnSave.Text", "保存并生效" },
            { "FormSet.btnResetDefaults.Text", "恢复出厂设置" },
            { "FormSet.ResetConfirm.Title", "恢复出厂设置" },
            { "FormSet.ResetConfirm.Message", "确定要恢复出厂默认参数和默认 ROI 区域吗？\n（工作台号和服务器地址将保留，点击“保存并生效”后正式应用）" },
            { "FormSet.ServerPlaceholder", "请输入 IP:端口，例如 192.168.1.100:8080" },
            { "FormSet.ServerHint", "IP:端口，例如 192.168.1.100:8080" },
            { "FormSet.ServerHintInvalid", "格式无效，请输入 IP:端口，例如 192.168.1.100:8080" },
            { "Warning.None", "待测" },
            { "Warning.Normal", "正常" },
            { "Warning.OverHeight", "超高" },
            { "Language.Toggle", "EN" },
            { "Tray.Title", "集装箱测量系统" },
            { "Tray.Tooltip", "集装箱测量系统正在后台运行" },
            { "Tray.MinimizedTip", "程序已最小化到系统托盘，单击托盘图标可恢复窗口。" },
            { "TouchKeyboard.Clear", "清空" },
            { "TouchKeyboard.Cancel", "取消" },
            { "TouchKeyboard.OK", "确定" },
            { "TouchKeyboard.IpPortHint", "格式：IP:端口，例如 192.168.1.100:8080（留空则不上报）" },
            { "TouchKeyboard.Range.Between", "{0}（范围：{1} ~ {2}）" },
            { "TouchKeyboard.Range.Minimum", "{0}（最小值：{1}）" },
            { "TouchKeyboard.Range.Maximum", "{0}（最大值：{1}）" },
            { "TouchKeyboard.Error.InvalidNumber", "请输入有效数字。" },
            { "TouchKeyboard.Error.IntegerOnly", "此字段只允许输入整数。" },
            { "TouchKeyboard.Error.BelowMinimum", "输入值不能小于 {0}。" },
            { "TouchKeyboard.Error.AboveMaximum", "输入值不能大于 {0}。" },
            { "TouchKeyboard.Error.InvalidIpPort", "请输入有效的 IPv4:端口，端口范围为 1 到 65535；留空表示不上报。" },
            { "Keyboard.Title.DeviceNo", "工作台编号" },
            { "Keyboard.Title.Server", "服务器地址" },
            { "Keyboard.Title.BoxLength", "箱规-长 (mm)" },
            { "Keyboard.Title.BoxWidth", "箱规-宽 (mm)" },
            { "Keyboard.Title.BoxHeight", "箱规-高 (mm)" },
            { "Keyboard.Title.HeightFilter", "过滤高度 (mm)" },
            { "Keyboard.Title.VoxelSize", "体素滤波 (mm)" },
            { "Keyboard.Title.RadiusFilter", "半径滤波 (mm)" },
            { "Keyboard.Title.RoiLength", "可用容积-长比例" },
            { "Keyboard.Title.RoiWidth", "可用容积-宽比例" },
            { "Keyboard.Title.UpperBand", "上采样 (mm)" },
            { "Keyboard.Title.LowerBand", "下采样 (mm)" },
            { "Keyboard.Title.TopMarginLength", "顶面切边-长轴 (mm)" },
            { "Keyboard.Title.TopMarginWidth", "顶面切边-短轴 (mm)" },
            { "Keyboard.Title.BottomMarginLength", "底面切边-长轴 (mm)" },
            { "Keyboard.Title.BottomMarginWidth", "底面切边-短轴 (mm)" }
        };
    }

    /// <summary>创建英文内置文案。</summary>
    private static Dictionary<string, string> CreateEnglishDictionary()
    {
        return new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "FormStart.Title", "CMS" },
            { "FormStart.btnStart.Text", "Start" },
            { "FormStart.btnStop.Text", "Stop" },
            { "FormStart.btn_setting.Text", "Settings" },
            { "FormStart.lblAppTitle.Text", "Volume & Height Vision" },
            { "FormStart.btnRgb.Text", "RGB Color" },
            { "FormStart.btnDepth.Text", "Depth View" },
            { "FormStart.lblResultTitle.Text", "Live Measurement" },
            { "FormStart.lblVolumeTitle.Text", "Fill Volume" },
            { "FormStart.lblSizeTitle.Text", "Box Size" },
            { "FormStart.lblLatencyTitle.Text", "Latency" },
            { "FormStart.lblDeviceTitle.Text", "Device Info" },
            { "FormStart.lblSerialTitle.Text", "Serial No." },
            { "FormStart.lblSdkTitle.Text", "SDK Ver." },
            { "FormStart.lblStationTitle.Text", "Station" },
            { "FormStart.lblServerTitle.Text", "Server" },
            { "FormStart.divider3.Text", "Camera Info" },
            { "FormStart.label1.Text", "Serial No." },
            { "FormStart.label2.Text", "Version" },
            { "FormStart.divider1.Text", "Volume" },
            { "FormStart.divider2.Text", "Status" },
            { "FormStart.btnCheckSafe.Text", "Measure ROI" },
            { "FormStart.btnCheckBack.Text", "Back ROI" },
            { "FormStart.btnCal.Text", "Calibrate" },
            { "FormStart.btnGetVolume.Text", "Trigger" },
            { "Status.NoWarnings", "No warnings" },
            { "Status.Ready", "Ready" },
            { "Status.CameraConnected", "Camera connected" },
            { "Status.MeasureSuccess", "MEASURE_SUCCESS" },
            { "FormStart.View.Rgb", "Live RGB" },
            { "FormStart.View.Depth", "Depth View" },
            { "FormStart.Server.Off", "Off" },
            { "FormSet.Title", "Settings" },
            { "FormSet.windowBar.Text", "Settings" },
            { "FormSet.lblSettingsTitle.Text", "Settings" },
            { "FormSet.lblGeneralTitle.Text", "General & Server" },
            { "FormSet.lblAlgorithmTitle.Text", "3D Frustum & Algorithm" },
            { "FormSet.lblFrustumTitle.Text", "3D Frustum Trim (mm)" },
            { "FormSet.collapseItem1.Text", "General" },
            { "FormSet.collapseItem2.Text", "Algorithm" },
            { "FormSet.divider2.Text", "Parameters" },
            { "FormSet.label20.Text", "Station" },
            { "FormSet.label7.Text", "Server" },
            { "FormSet.label1.Text", "Box (mm)" },
            { "FormSet.label6.Text", "Height Filter (mm)" },
            { "FormSet.label4.Text", "Voxel Size (mm)" },
            { "FormSet.label2.Text", "Radius Filter (mm)" },
            { "FormSet.label3.Text", "Volume ROI - Length (%)" },
            { "FormSet.label5.Text", "Height Band (mm)" },
            { "FormSet.labelTopTrim.Text", "Top Trim (mm)" },
            { "FormSet.labelTopMarginLength.Text", "Top Long" },
            { "FormSet.labelTopMarginWidth.Text", "Top Short" },
            { "FormSet.labelBottomTrim.Text", "Bottom Trim (mm)" },
            { "FormSet.labelBottomMarginLength.Text", "Bottom Long" },
            { "FormSet.labelBottomMarginWidth.Text", "Bottom Short" },
            { "FormSet.label11.Text", "Depth Align" },
            { "FormSet.lblLength.Text", "L" },
            { "FormSet.lblWidth.Text", "W" },
            { "FormSet.lblHeight.Text", "H" },
            { "FormSet.lblRoiWidth.Text", "Volume ROI - Width (%)" },
            { "FormSet.lblUpper.Text", "Upper Sample (mm)" },
            { "FormSet.lblDown.Text", "Lower Sample (mm)" },
            { "FormSet.btnCancel.Text", "Cancel" },
            { "FormSet.btnSave.Text", "Save & Apply" },
            { "FormSet.btnResetDefaults.Text", "Reset Defaults" },
            { "FormSet.ResetConfirm.Title", "Reset Defaults" },
            { "FormSet.ResetConfirm.Message", "Reset all crate, algorithm, and ROI parameters to factory defaults?\n(Station code and server address will be kept. Click Save & Apply to confirm.)" },
            { "FormSet.ServerPlaceholder", "Enter IP:Port, e.g. 192.168.1.100:8080" },
            { "FormSet.ServerHint", "IP:Port, e.g. 192.168.1.100:8080" },
            { "FormSet.ServerHintInvalid", "Invalid format. Enter IP:Port, e.g. 192.168.1.100:8080" },
            { "Warning.None", "Standby" },
            { "Warning.Normal", "Normal" },
            { "Warning.OverHeight", "Over Height" },
            { "Language.Toggle", "中文" },
            { "Tray.Title", "Container Measurement System" },
            { "Tray.Tooltip", "Container Measurement System is running" },
            { "Tray.MinimizedTip", "The application was minimized to the system tray. Click the tray icon to restore it." },
            { "TouchKeyboard.Clear", "Clear" },
            { "TouchKeyboard.Cancel", "Cancel" },
            { "TouchKeyboard.OK", "OK" },
            { "TouchKeyboard.IpPortHint", "Format: IP:Port, e.g. 192.168.1.100:8080 (empty = disabled)" },
            { "TouchKeyboard.Range.Between", "{0} (range: {1} to {2})" },
            { "TouchKeyboard.Range.Minimum", "{0} (minimum: {1})" },
            { "TouchKeyboard.Range.Maximum", "{0} (maximum: {1})" },
            { "TouchKeyboard.Error.InvalidNumber", "Enter a valid number." },
            { "TouchKeyboard.Error.IntegerOnly", "This field accepts integers only." },
            { "TouchKeyboard.Error.BelowMinimum", "The value cannot be less than {0}." },
            { "TouchKeyboard.Error.AboveMaximum", "The value cannot be greater than {0}." },
            { "TouchKeyboard.Error.InvalidIpPort", "Enter a valid IPv4:Port with a port from 1 to 65535; leave empty to disable uploads." },
            { "Keyboard.Title.DeviceNo", "Station ID" },
            { "Keyboard.Title.Server", "Server Address" },
            { "Keyboard.Title.BoxLength", "Box Length (mm)" },
            { "Keyboard.Title.BoxWidth", "Box Width (mm)" },
            { "Keyboard.Title.BoxHeight", "Box Height (mm)" },
            { "Keyboard.Title.HeightFilter", "Height Filter (mm)" },
            { "Keyboard.Title.VoxelSize", "Voxel Size (mm)" },
            { "Keyboard.Title.RadiusFilter", "Radius Filter (mm)" },
            { "Keyboard.Title.RoiLength", "Volume ROI Length" },
            { "Keyboard.Title.RoiWidth", "Volume ROI Width" },
            { "Keyboard.Title.UpperBand", "Upper Height Band (mm)" },
            { "Keyboard.Title.LowerBand", "Lower Height Band (mm)" },
            { "Keyboard.Title.TopMarginLength", "Top Trim - Long Axis (mm)" },
            { "Keyboard.Title.TopMarginWidth", "Top Trim - Short Axis (mm)" },
            { "Keyboard.Title.BottomMarginLength", "Bottom Trim - Long Axis (mm)" },
            { "Keyboard.Title.BottomMarginWidth", "Bottom Trim - Short Axis (mm)" }
        };
    }
}
