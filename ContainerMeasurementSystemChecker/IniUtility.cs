using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SieansCommon
{
    public class IniUtility
    {
        // 导入 Windows API 函数用于读取 INI 文件
        [DllImport("kernel32")]
        private static extern int GetPrivateProfileString(string section, string key, string def, StringBuilder retVal, int size, string filePath);

        // 导入 Windows API 函数用于写入 INI 文件
        [DllImport("kernel32")]
        private static extern long WritePrivateProfileString(string section, string key, string val, string filePath);

        private readonly string _filePath;

        public IniUtility(string filePath)
        {
            _filePath = filePath;
        }

        /// <summary>
        /// 读取 INI 文件中的键值
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <returns>键对应的值，如果不存在则返回空字符串</returns>
        public string ReadValue(string section, string key)
        {
            StringBuilder temp = new StringBuilder(255);
            GetPrivateProfileString(section, key, "", temp, 255, _filePath);
            return temp.ToString();
        }

        /// <summary>
        /// 写入值到 INI 文件
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        /// <param name="value">要写入的值</param>
        public void WriteValue(string section, string key, string value)
        {
            string directory = Path.GetDirectoryName(Path.GetFullPath(_filePath));
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            WritePrivateProfileString(section, key, value, _filePath);
        }

        /// <summary>
        /// 删除指定节下的指定键
        /// </summary>
        /// <param name="section">节名</param>
        /// <param name="key">键名</param>
        public void DeleteKey(string section, string key)
        {
            WritePrivateProfileString(section, key, null, _filePath);
        }

        /// <summary>
        /// 删除指定节
        /// </summary>
        /// <param name="section">节名</param>
        public void DeleteSection(string section)
        {
            WritePrivateProfileString(section, null, null, _filePath);
        }
    }
}
