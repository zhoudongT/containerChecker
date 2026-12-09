
using System;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace ContainerMeasurementSystem
{
    /// <summary>定义后端 measure/saveVolume 接口使用的测量 JSON 契约。</summary>
    public class MeasurementPayload
    {
        public string operationPointCode { get; set; }
        public string errorCode { get; set; }
        public string cameraSerial { get; set; }
        public float length { get; set; }
        public float width { get; set; }
        public float height { get; set; }
        public string volume { get; set; }
    }

    public sealed class BgHttpUploader : IDisposable
    {
        private readonly HttpClient http;
        private readonly JavaScriptSerializer serializer = new JavaScriptSerializer();
        private readonly Timer timer;
        private readonly object gate = new object();
        private MeasurementPayload latest;           // 仅保留最后一条
        private DateTime lastSentUtc = DateTime.MinValue;
        private readonly TimeSpan minInterval = TimeSpan.FromSeconds(1);
        private readonly string relativePath = "measure/saveVolume";
        private volatile bool disposed;
        private int _sending;

        /// <summary>创建复用单个 HttpClient 的后台上传器，并规范化服务端基础地址。</summary>
        public BgHttpUploader(string baseUrl, int timeoutMs = 600, int checkPeriodMs = 250)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                throw new ArgumentException("RequestUrl is empty.");
            }

            http = new HttpClient
            {
                BaseAddress = NormalizeBaseAddress(baseUrl),
                Timeout = TimeSpan.FromMilliseconds(timeoutMs)
            };

            // 250ms 检查一次是否到了发送时机
            timer = new Timer(async _ => await TryFlushAsync().ConfigureAwait(false),
                              null, dueTime: 0, period: checkPeriodMs);
        }

        /// <summary>由 UI 线程更新待发送的最新测量值，不累积历史队列。</summary>
        public void Update(MeasurementPayload payload)
        {
            if (payload == null)
            {
                return;
            }

            lock (gate)
            {
                latest = payload;  // 覆盖旧的，避免堆积
            }
        }

        /// <summary>在最小发送间隔到达后上传快照，并阻止定时器回调重入。</summary>
        private async Task TryFlushAsync()
        {
            if (disposed || Interlocked.CompareExchange(ref _sending, 1, 0) != 0)
            {
                return;
            }

            try
            {
                MeasurementPayload snapshot;
                lock (gate)
                {
                    if (latest == null || DateTime.UtcNow - lastSentUtc < minInterval)
                    {
                        return;
                    }

                    snapshot = latest;
                    latest = null;
                    lastSentUtc = DateTime.UtcNow;
                }

                string json = serializer.Serialize(snapshot);
                using (var content = new StringContent(json, Encoding.UTF8, "application/json"))
                using (HttpResponseMessage response = await http.PostAsync(relativePath, content).ConfigureAwait(false))
                {
                    if (!response.IsSuccessStatusCode)
                    {
                        Debug.WriteLine("Upload failed with HTTP status " + (int)response.StatusCode + ".");
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Upload failed: " + ex);
            }
            finally
            {
                Interlocked.Exchange(ref _sending, 0);
            }
        }

        /// <summary>补全缺失的协议并保证 BaseAddress 以斜杠结尾。</summary>
        private static Uri NormalizeBaseAddress(string baseUrl)
        {
            string normalized = baseUrl.Trim();
            if (!normalized.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                && !normalized.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                normalized = "http://" + normalized;
            }

            normalized = normalized.TrimEnd('/') + "/";
            return new Uri(normalized, UriKind.Absolute);
        }

        /// <summary>停止定时器并释放复用的 HttpClient。</summary>
        public void Dispose()
        {
            disposed = true;
            timer?.Dispose();
            http?.Dispose();
        }
    }

}
