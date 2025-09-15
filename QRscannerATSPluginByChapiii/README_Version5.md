```markdown
# BVE5 QR Scanner Solution (C#)

プロジェクト構成
- WebcamQrScanner (Console, .NET 6)
  - Webカメラで紙のQRを読み取り、5桁の整理券番号のみを `http://localhost:34567/qr` に JSON POST します。
  - 依存: OpenCvSharp4.Windows, ZXing.Net

- BvePlugin (Class Library, .NET Framework 4.7.2)
  - HttpListener で `http://localhost:34567/` を監視し、`/qr` へ POST が来たらイベントを発行。
  - BVE5 のプラグインライフサイクル（Load / Elapse / Dispose）に接続して利用してください。
  - reservation API の呼び出しは仮実装です。実運用では認証・URLを設定してください。

ビルド手順
1. Visual Studio で BveQrScanner.sln を開く
2. NuGet パッケージを復元（Visual Studio が自動で行います）
   - WebcamQrScanner は OpenCvSharp4.Windows と ZXing.Net を参照します
3. WebcamQrScanner をスタートアップにして実行。カメラに紙のQR（5桁数字）をかざすと `http://localhost:34567/qr` に送信されます。
4. BvePlugin の QrAtsListener をテストするには、プロジェクトに簡易ホスト（コンソールの Main）を追加して listener を Start し、curl/Postman で POST して受信確認してください。

簡単な受信テスト（curl）
curl -X POST http://localhost:34567/qr -H "Content-Type: application/json" -d "{\"code\":\"12345\"}"

注意
- HttpListener の prefix を localhost に限定してください（外部公開しない）
- Firewallや管理者権限に注意（もし http://+:34567/ 等を使う場合は netsh によるACL設定が必要）
- カメラ番号や解像度、照明を調整すると読み取り精度が上がります
```