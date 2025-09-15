using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using OpenCvSharp;
using OpenCvSharp.Extensions;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

// 使い方:
// - 実行するとカメラの映像を表示し、QRを読み取ると "QR:{内容}" を UDP 127.0.0.1:17225 に送信します。
// - ESCキーで終了します。
class Program
{
    private const string UdpHost = "127.0.0.1";
    private const int UdpPort = 17225;
    private const int CameraIndex = 0; // カメラが複数ある場合は変更
    private const int MinSendIntervalMs = 300; // 送信間隔制限（スパム抑制）

    static void Main(string[] args)
    {
        using var cap = new VideoCapture(CameraIndex);
        if (!cap.IsOpened())
        {
            Console.WriteLine("カメラを開けませんでした。");
            return;
        }

        using var socket = new UdpClient();
        var remote = new IPEndPoint(IPAddress.Parse(UdpHost), UdpPort);

        var reader = new BarcodeReader
        {
            AutoRotate = true,
            Options = new DecodingOptions
            {
                TryHarder = true,
                PossibleFormats = new[]
                {
                    BarcodeFormat.QR_CODE,
                    BarcodeFormat.CODE_128,
                    BarcodeFormat.CODE_39,
                    BarcodeFormat.EAN_13,
                    BarcodeFormat.EAN_8
                }
            }
        };

        using var frame = new Mat();
        Cv2.NamedWindow("Camera", WindowFlags.AutoSize);

        string? lastText = null;
        var lastSentAt = DateTime.MinValue;

        Console.WriteLine($"QR送信ブリッジ起動: 見つかったQRを UDP {UdpHost}:{UdpPort} へ送信。ESCで終了");

        while (true)
        {
            cap.Read(frame);
            if (frame.Empty())
            {
                if (Cv2.WaitKey(1) == 27) break;
                continue;
            }

            // 表示（任意）
            Cv2.ImShow("Camera", frame);

            using (var bmp = BitmapConverter.ToBitmap(frame))
            {
                var result = reader.Decode(bmp);
                if (result != null && !string.IsNullOrWhiteSpace(result.Text))
                {
                    var now = DateTime.UtcNow;
                    if (result.Text != lastText && (now - lastSentAt).TotalMilliseconds >= MinSendIntervalMs)
                    {
                        lastText = result.Text.Trim();
                        lastSentAt = now;

                        var payload = "QR:" + lastText;
                        var bytes = Encoding.UTF8.GetBytes(payload);
                        socket.Send(bytes, bytes.Length, remote);

                        Console.WriteLine($"送信 -> {payload}");
                    }
                }
            }

            if (Cv2.WaitKey(1) == 27) break; // ESC
        }

        Cv2.DestroyAllWindows();
    }
}