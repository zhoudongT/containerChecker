using Microsoft.Win32;
using System;
using System.Runtime.InteropServices;

namespace ContainerMeasurementSystem
{
    /// <summary>维持工业电脑运行状态，并在系统电源状态变化后恢复防休眠设置。</summary>
    public sealed class PowerManager : IDisposable
    {
        [Flags]
        private enum ExecutionState : uint
        {
            SystemRequired = 0x00000001,
            DisplayRequired = 0x00000002,
            AwayModeRequired = 0x00000040,
            Continuous = 0x80000000
        }

        private bool _disposed;

        /// <summary>创建电源管理器并监听系统级电源模式变化。</summary>
        public PowerManager()
        {
            SystemEvents.PowerModeChanged += SystemEvents_PowerModeChanged;
        }

        /// <summary>在系统挂起、恢复或状态改变时转发对应的电源模式事件。</summary>
        public event EventHandler<PowerModeChangedEventArgs> PowerModeChanged;

        /// <summary>持续请求系统、显示器和离开模式保持唤醒。</summary>
        public void PreventSleep()
        {
            ThrowIfDisposed();
            SetThreadExecutionState(
                ExecutionState.Continuous
                | ExecutionState.SystemRequired
                | ExecutionState.DisplayRequired
                | ExecutionState.AwayModeRequired);
        }

        /// <summary>撤销当前线程的持续唤醒请求，恢复系统默认电源策略。</summary>
        public void AllowSleep()
        {
            ThrowIfDisposed();
            SetThreadExecutionState(ExecutionState.Continuous);
        }

        /// <summary>重新提交持续唤醒请求，用于长时间运行和恢复后的定期保活。</summary>
        public void RefreshPreventSleep()
        {
            PreventSleep();
        }

        /// <summary>恢复默认电源策略并移除静态系统事件订阅。</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            SystemEvents.PowerModeChanged -= SystemEvents_PowerModeChanged;
            SetThreadExecutionState(ExecutionState.Continuous);
            _disposed = true;
        }

        /// <summary>在系统恢复时重建唤醒请求，并把电源模式变化转发给窗口。</summary>
        private void SystemEvents_PowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (_disposed)
            {
                return;
            }

            if (e.Mode == PowerModes.Resume)
            {
                PreventSleep();
            }

            EventHandler<PowerModeChangedEventArgs> handler = PowerModeChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        /// <summary>阻止已释放的管理器再次注册线程执行状态。</summary>
        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(GetType().FullName);
            }
        }

        /// <summary>向 Windows 注册当前线程需要保持的执行状态。</summary>
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern ExecutionState SetThreadExecutionState(ExecutionState esFlags);
    }
}
