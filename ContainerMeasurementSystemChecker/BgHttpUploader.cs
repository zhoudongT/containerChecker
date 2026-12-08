
using AntdUI;
using ContainerMeasurementSystem.Properties;
using RestSharp;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ContainerMeasurementSystem
{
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
        private readonly Timer timer;
        private readonly object gate = new object();
        private MeasurementPayload latest;           // 仅保留最后一条
        private DateTime lastSentUtc = DateTime.MinValue;
        private readonly TimeSpan minInterval = TimeSpan.FromSeconds(1);
        private readonly string relativePath = "/measure/saveVolume";
        private bool disposed;

        public BgHttpUploader(string baseUrl, int timeoutMs = 600, int checkPeriodMs = 250)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
                throw new ArgumentException("RequestUrl is empty.");

            http = new HttpClient
            {
                BaseAddress = new Uri("http://" + baseUrl),
                Timeout = TimeSpan.FromMilliseconds(timeoutMs)
            };

            // 250ms 检查一次是否到了发送时机
            timer = new Timer(async _ => await TryFlushAsync().ConfigureAwait(false),
                              null, dueTime: 0, period: checkPeriodMs);
        }

        // UI 线程调用：只更新“最新值”，O(1)
        public void Update(MeasurementPayload payload)
        {
            if (payload == null) return;
            lock (gate)
            {
                latest = payload;  // 覆盖旧的，避免堆积
            }
        }

        private async Task TryFlushAsync()
        {
            if (disposed) return;

            MeasurementPayload snapshot = null;
            lock (gate)
            {
                if (latest == null) return;
                if (DateTime.UtcNow - lastSentUtc < minInterval) return;

                snapshot = latest;
                latest = null;                   // 取走快照，清空缓存
                lastSentUtc = DateTime.UtcNow;   // 记下本次发送时刻
            }

            try
            {
                var json = JsonSerializer.Serialize(snapshot);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                try
                {
                    if (Settings.Default.RequestUrl.Trim().Length > 0)
                    {
                       var client = new RestClient();
                        var request = new RestRequest("http://" + Settings.Default.RequestUrl + "/measure/saveVolume", Method.Post);
                        request.AddHeader("Content-Type", "application/json");
                        request.AddStringBody(json.ToString().Trim(), RestSharp.DataFormat.Json);
                        request.Timeout = TimeSpan.FromMilliseconds(500);
                        RestResponse response = client.Execute(request);
                        if (response.Content != null)
                        {

                        }
                    }
                }
                catch (Exception ex)
                {

                }
                // 可选：if (!resp.IsSuccessStatusCode) 记录日志
            }
            catch (Exception ex)
            {
                // 不要弹框；写日志即可，下一次循环仍会发“最新”一条
                System.Diagnostics.Debug.WriteLine($"Upload failed: {ex}");
            }
        }

        public void Dispose()
        {
            disposed = true;
            timer?.Dispose();
            http?.Dispose();
        }
    }

}
