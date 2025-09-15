using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace BvePlugin
{
    // BVE5 のプラグイン側で呼び出すことを想定したクラス（Load / Elapse / Dispose に接続して使ってください）
    public class BvePluginSkeleton : IDisposable
    {
        private QrAtsListener listener;
        private HttpClient http = new HttpClient();

        private string lastQr;
        private bool lastQrReserved;
        private DateTime lastChecked = DateTime.MinValue;

        // 設定（実運用時に変更してください）
        private readonly string reservationApiBase = "https://example.com/api/reservations";

        public void Load()
        {
            listener = new QrAtsListener("http://localhost:34567/");
            listener.QrReceived += async (s, e) => await OnQrReceived(e.Code);
            listener.Start();
            Console.WriteLine("BVE: QR ATS listener started.");
        }

        private async Task OnQrReceived(string code)
        {
            Console.WriteLine($"Plugin received QR: {code}");
            lastQr = code;
            lastChecked = DateTime.MinValue;

            // 予約API確認（仮実装）
            try
            {
                var apiUrl = $"{reservationApiBase}/{Uri.EscapeDataString(code)}";
                using var resp = await http.GetAsync(apiUrl);
                if (resp.IsSuccessStatusCode)
                {
                    var body = await resp.Content.ReadAsStringAsync();
                    try
                    {
                        var doc = JsonDocument.Parse(body);
                        if (doc.RootElement.TryGetProperty("reserved", out var reservedEl) && reservedEl.ValueKind == JsonValueKind.True)
                        {
                            lastQrReserved = true;
                        }
                        else
                        {
                            lastQrReserved = false;
                        }
                    }
                    catch (JsonException)
                    {
                        lastQrReserved = false;
                    }
                }
                else
                {
                    lastQrReserved = false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Reservation check failed: {ex.Message}");
                lastQrReserved = false;
            }

            lastChecked = DateTime.UtcNow;
        }

        // BVE5 の Elapse 相当の周期で呼ぶことを想定
        public void Elapse(double elapsedSeconds)
        {
            if (lastChecked > DateTime.MinValue)
            {
                if (!lastQrReserved)
                {
                    Console.WriteLine($"整理券 {lastQr} は予約無し -> ATSアクションを実行");
                    ApplyAtsAction();
                }
                else
                {
                    Console.WriteLine($"整理券 {lastQr} は予約有り -> 正常運転");
                }

                lastChecked = DateTime.MinValue;
            }
        }

        private void ApplyAtsAction()
        {
            // BVE5 の API に合わせてここを書き換えてください（ブレーキ・非常停止等）
            Console.WriteLine("（ここをBVE5 API呼び出しに置換してください）");
        }

        public void Dispose()
        {
            listener?.Dispose();
            http?.Dispose();
        }
    }
}