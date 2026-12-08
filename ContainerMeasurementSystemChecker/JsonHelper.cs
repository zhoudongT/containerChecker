
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SieansCommon
{
    public class LangSlectItem 
    {
        public String langName { set; get; }
        public String langValue { set; get; }
    }

    public static class JsonHelper
    {

        public static List<LangSlectItem> GetLangSlectItems() {
            List<LangSlectItem> items = new List<LangSlectItem>();
            items = LoadFromFile<List<LangSlectItem>>("common.json");
            return items;
        }

        public static T LoadFromFile<T>(string filename)
        {
            string path = Path.Combine("./", "Languages", filename);
            if (!File.Exists(path))
                throw new FileNotFoundException($"JSON 文件 {filename} 不存在");

            string json = File.ReadAllText(path, Encoding.UTF8);
            return JsonConvert.DeserializeObject<T>(json);
        }

        public static void SaveToFile(object data, string filename)
        {
            string path = Path.Combine(Application.StartupPath, filename);
            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(path, json, Encoding.UTF8);
        }

        public static dynamic LoadDynamic(string filename)
        {
            string path = Path.Combine(Application.StartupPath, filename);
            return JToken.Parse(File.ReadAllText(path));
        }
    }
}
