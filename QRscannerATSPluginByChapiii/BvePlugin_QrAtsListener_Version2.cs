using System;
using System.IO;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace BvePlugin
{
    public class QrReceivedEventArgs : EventArgs
    {
        public string Code { get; init; }
    }

    public class QrAtsListener : IDisposable
    {
        private readonly HttpListener listener;
        private CancellationTokenSource cts;

        public event EventHandler<QrReceivedEventArgs> QrReceived;

        public QrAtsListener(string prefix = "http://localhost:34567/")
        {
            if (!HttpListener.IsSupported) throw new NotSupportedException("HttpListener is not supported on this platform.");
            listener = new HttpListener();
            listener.Prefixes.Add(prefix);
        }

        public void Start()
        {
            if (cts != null) return;
            cts = new CancellationTokenSource();
            listener.Start();
            _ = Task.Run(() => LoopAsync(cts.Token));
        }

        public void Stop()
        {
            if (cts == null) return;
            cts.Cancel();
            try { listener.Stop(); } catch { }
            cts = null;
        }

        private async Task LoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                HttpListenerContext ctx = null;
                try
                {
                    ctx = await listener.GetContextAsync();
                }
                catch (HttpListenerException) { break; }
                catch (ObjectDisposedException) { break; }
                catch (Exception ex)
                {
                    Console.WriteLine($"Listener error: {ex}");
                    await Task.Delay(100);
                    continue;
                }

                _ = Task.Run(async () =>
                {
                    try
                    {
                        if (ctx.Request.HttpMethod == "POST" && ctx.Request.Url.AbsolutePath.Equals("/qr", StringComparison.OrdinalIgnoreCase))
                        {
                            using var sr = new StreamReader(ctx.Request.InputStream, ctx.Request.ContentEncoding);
                            var body = await sr.ReadToEndAsync();
                            try
                            {
                                var doc = JsonDocument.Parse(body);
                                if (doc.RootElement.TryGetProperty("code", out var codeEl))
                                {
                                    var code = codeEl.GetString()?.Trim();
                                    if (!string.IsNullOrEmpty(code) && Regex.IsMatch(code, @"^\d{5}$"))
                                    {
                                        QrReceived?.Invoke(this, new QrReceivedEventArgs { Code = code });
                                        ctx.Response.StatusCode = 200;
                                        await ctx.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("OK"));
                                    }
                                    else
                                    {
                                        ctx.Response.StatusCode = 400;
                                        await ctx.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes("Invalid code format"));
                                    }
                                }
                                else
                                {
                                    ctx.Response.StatusCode = 400;
                                }
                            }
                            catch (JsonException)
                            {
                                ctx.Response.StatusCode = 400;
                            }
                        }
                        else
                        {
                            ctx.Response.StatusCode = 404;
                        }
                    }
                    catch { }
                    finally
                    {
                        try { ctx.Response.OutputStream.Close(); } catch { }
                    }
                });
            }
        }

        public void Dispose()
        {
            Stop();
            try { listener.Close(); } catch { }
        }
    }
}