using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using static System.Net.Mime.MediaTypeNames;
using System.Windows.Forms;
using System.Runtime.CompilerServices;

public static class LanguageManager
{
    public static String nowLanguage;
    private static Dictionary<string, string> _languageDict = new Dictionary<string, string>();

    public static void LoadLanguage(string langCode)
    {
        nowLanguage = langCode;
        string filePath = Path.Combine("./", "Languages", $"{langCode}.json");
        if (File.Exists(filePath))
        {
            string json = File.ReadAllText(filePath);
            _languageDict = JsonConvert.DeserializeObject<Dictionary<string, string>>(json);
        }
    }

    public static string GetText(string key)
    {
        return _languageDict.TryGetValue(key, out string value) ? value : key;
    }

    public static void ApplyLanguage(Form form)
    {
        // 应用窗体标题
        string titleKey = $"{form.Name}.Title";
        if (LanguageManager.GetText(titleKey) != titleKey)
        {
            form.Text = LanguageManager.GetText(titleKey);
        }

        // 递归遍历所有控件
        foreach (Control ctrl in form.Controls)
        {
            ApplyToControl(ctrl);
        }
    }

    private static void ApplyToControl(Control ctrl)
    {
        // 处理当前控件
        string textKey = $"{ctrl.Name}.Text";
        if (LanguageManager.GetText(textKey) != textKey)
        {
            ctrl.Text = LanguageManager.GetText(textKey);
        }

        // 递归处理子控件
        if (ctrl.HasChildren)
        {
            foreach (Control child in ctrl.Controls)
            {
                ApplyToControl(child);
            }
        }

        // 特殊处理 MenuStrip/ToolStrip
        if (ctrl is MenuStrip menu)
        {
            ApplyToToolStripItems(menu.Items);
        }
        if (ctrl is  AntdUI.Table table)
        {
            ApplyToToolTable(table);
        }
    }
    private static void ApplyToToolTable(AntdUI.Table item)
    {
      
        string textKey = $"{item.Name}.EmptyText";
        if (LanguageManager.GetText(textKey) != textKey)
        {
            item.EmptyText = LanguageManager.GetText(textKey);
        }
    }
    private static void ApplyToToolStripItems(ToolStripItemCollection items)
    {
        foreach (ToolStripItem item in items)
        {
            string textKey = $"{item.Name}.Text";
            if (LanguageManager.GetText(textKey) != textKey)
            {
                item.Text = LanguageManager.GetText(textKey);
            }

            if (item is ToolStripDropDownItem dropDownItem && dropDownItem.HasDropDownItems)
            {
                ApplyToToolStripItems(dropDownItem.DropDownItems);
            }
        }
    }
}