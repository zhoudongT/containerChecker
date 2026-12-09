using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ContainerMeasurementSystem
{
    internal static class Program
    {
        /// <summary>
        /// 应用程序的主入口点。
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FormStart());
        }

        /// <summary>
        /// 记录 WinForms UI 线程未处理的异常，并确保日志失败不会继续影响应用程序。
        /// </summary>
        private static void OnThreadException(object sender, System.Threading.ThreadExceptionEventArgs e)
        {
            LogUnhandledException(e == null ? null : e.Exception, false);
        }

        /// <summary>
        /// 记录非 UI 线程未处理的异常，并确保日志失败不会继续影响应用程序。
        /// </summary>
        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            LogUnhandledException(e == null ? null : e.ExceptionObject, e != null && e.IsTerminating);
        }

        /// <summary>
        /// 将异常写入调试输出和应用程序目录下的 crash.log；日志操作本身永不向外抛出异常。
        /// </summary>
        private static void LogUnhandledException(object exceptionObject, bool isTerminating)
        {
            try
            {
                string exceptionText = exceptionObject == null
                    ? "Unknown managed exception."
                    : exceptionObject.ToString();
                string line = string.Format(
                    "[{0:yyyy-MM-dd HH:mm:ss.fff}] terminating={1} {2}{3}",
                    DateTime.Now,
                    isTerminating,
                    exceptionText,
                    Environment.NewLine);
                Debug.WriteLine(line);
                File.AppendAllText(
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"),
                    line);
            }
            catch
            {
            }
        }
    }
}
