using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace VRBoxing.Khoa
{
    // Exactly one sender and one receiver. Unity objects are accessed only by the main thread.
    internal sealed class ArenaSocket : IDisposable
    {
        private readonly ClientWebSocket ws = new ClientWebSocket();
        private readonly CancellationTokenSource stop = new CancellationTokenSource();
        private readonly SemaphoreSlim available = new SemaphoreSlim(0);
        private readonly ConcurrentQueue<string> outbound = new ConcurrentQueue<string>();
        internal readonly ConcurrentQueue<string> Inbox = new ConcurrentQueue<string>();
        internal volatile bool Closed;

        internal ArenaSocket(Uri uri)
        {
            Task.Run(() => Run(uri));
        }

        private async Task Run(Uri endpoint)
        {
            Task sender = null;
            try
            {
                stop.CancelAfter(8000);
                await ws.ConnectAsync(endpoint, stop.Token).ConfigureAwait(false);
                stop.CancelAfter(Timeout.Infinite);
                sender = SendLoop();
                var buffer = new byte[8192];
                while (!stop.IsCancellationRequested)
                {
                    int used = 0;
                    WebSocketReceiveResult result;
                    do
                    {
                        if (used == buffer.Length) throw new InvalidDataException();
                        result = await ws.ReceiveAsync(new ArraySegment<byte>(buffer, used, buffer.Length-used),
                            stop.Token).ConfigureAwait(false);
                        if (result.MessageType != WebSocketMessageType.Text) return;
                        used += result.Count;
                    } while (!result.EndOfMessage);
                    if (Inbox.Count >= 150) return;
                    Inbox.Enqueue(Encoding.UTF8.GetString(buffer, 0, used));
                }
            }
            catch (Exception) { /* No OAuth URL or session data in logs. UI offers reconnect. */ }
            finally
            {
                Dispose();
                if (sender != null) await sender.ConfigureAwait(false);
                ws.Dispose();
            }
        }

        private async Task SendLoop()
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    await available.WaitAsync(stop.Token).ConfigureAwait(false);
                    if (!outbound.TryDequeue(out string data)) continue;
                    var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(data));
                    await ws.SendAsync(bytes, WebSocketMessageType.Text, true, stop.Token).ConfigureAwait(false);
                }
            }
            catch (Exception) { Dispose(); }
        }

        internal void Post(string json)
        {
            if (Closed) return;
            if (outbound.Count >= 32) { Dispose(); return; }
            outbound.Enqueue(json);
            available.Release();
        }

        public void Dispose()
        {
            if (Closed) return;
            Closed = true;
            stop.Cancel();
        }
    }
}
