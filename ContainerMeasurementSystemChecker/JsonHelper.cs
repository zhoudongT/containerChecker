using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace SieansCommon
{
    /// <summary>描述语言选择列表中的显示名称和语言代码。</summary>
    public class LangSlectItem
    {
        public string langName { get; set; }
        public string langValue { get; set; }
    }

    /// <summary>使用 .NET Framework 内置序列化器读取和保存简单 JSON 配置。</summary>
    public static class JsonHelper
    {
        /// <summary>从 Languages/common.json 加载可选语言列表。</summary>
        public static List<LangSlectItem> GetLangSlectItems()
        {
            return LoadFromFile<List<LangSlectItem>>("common.json");
        }

        /// <summary>从 Languages 目录读取指定 JSON 文件并反序列化为目标类型。</summary>
        public static T LoadFromFile<T>(string filename)
        {
            string path = Path.Combine("./", "Languages", filename);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("JSON 文件 " + filename + " 不存在", path);
            }

            string json = File.ReadAllText(path, Encoding.UTF8);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            return serializer.Deserialize<T>(json);
        }

        /// <summary>把对象序列化到应用目录下的指定 JSON 文件。</summary>
        public static void SaveToFile(object data, string filename)
        {
            string path = Path.Combine(Application.StartupPath, filename);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(data);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        /// <summary>把指定 JSON 文件解析为可由 dynamic 访问的字典和数组对象图。</summary>
        public static dynamic LoadDynamic(string filename)
        {
            string path = Path.Combine(Application.StartupPath, filename);
            JavaScriptSerializer serializer = new JavaScriptSerializer();
            return serializer.DeserializeObject(File.ReadAllText(path, Encoding.UTF8));
        }
    }
}
