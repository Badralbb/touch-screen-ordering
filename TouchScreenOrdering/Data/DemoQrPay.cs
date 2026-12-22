using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace TouchScreenOrdering.Data;

internal static class DemoQrPay
{
    public const int Port = 5080;

    private static readonly object Gate = new();
    private static TcpListener? _listener;

    private static readonly ConcurrentDictionary<string, TaskCompletionSource<bool>> Waiting = new();

    public sealed record Session(string Url, Task Scanned, Action Cancel);

    public static Session Begin()
    {
        EnsureListening();

        string code = Guid.NewGuid().ToString("N")[..12];
        var scanned = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        Waiting[code] = scanned;

        return new Session($"http://{LocalAddress()}:{Port}/pay/{code}", scanned.Task, () =>
        {
            if (Waiting.TryRemove(code, out var waiting))
                waiting.TrySetCanceled();
        });
    }

    private static void EnsureListening()
    {
        lock (Gate)
        {
            if (_listener != null)
                return;
            var listener = new TcpListener(IPAddress.Any, Port);
            listener.Start();
            _listener = listener;
            _ = AcceptLoop(listener);
        }
    }

    private static async Task AcceptLoop(TcpListener listener)
    {
        while (true)
        {
            TcpClient client;
            try
            {
                client = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
            }
            catch (Exception)
            {
                return;
            }
            _ = Handle(client);
        }
    }

    private static async Task Handle(TcpClient client)
    {
        using (client)
        {
            try
            {
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                var stream = client.GetStream();

                var buffer = new byte[4096];
                int length = 0;
                while (length < buffer.Length)
                {
                    int read = await stream.ReadAsync(buffer.AsMemory(length), timeout.Token).ConfigureAwait(false);
                    if (read == 0)
                        break;
                    length += read;
                    if (Encoding.ASCII.GetString(buffer, 0, length).Contains("\r\n"))
                        break;
                }

                string[] request = Encoding.ASCII.GetString(buffer, 0, length).Split('\r', '\n')[0].Split(' ');
                bool paid = request.Length >= 2
                            && request[0] == "GET"
                            && request[1].StartsWith("/pay/", StringComparison.Ordinal)
                            && Waiting.TryRemove(request[1][5..].Split('?')[0], out var waiting)
                            && waiting.TrySetResult(true);

                byte[] body = Encoding.UTF8.GetBytes(Page(paid));
                byte[] head = Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 {(paid ? "200 OK" : "404 Not Found")}\r\n" +
                    "Content-Type: text/html; charset=utf-8\r\n" +
                    $"Content-Length: {body.Length}\r\n" +
                    "Cache-Control: no-store\r\n" +
                    "Connection: close\r\n\r\n");
                await stream.WriteAsync(head, timeout.Token).ConfigureAwait(false);
                await stream.WriteAsync(body, timeout.Token).ConfigureAwait(false);
            }
            catch (Exception)
            {
            }
        }
    }

    private static string Page(bool paid)
    {
        string mark = paid ? "&#10003;" : "!";
        string color = paid ? "#15803D" : "#C2410C";
        string title = paid ? "Төлбөр төлөгдлөө" : "QR код хүчингүй байна";
        string text = paid
            ? "Баярлалаа! Захиалгын дугаараа киоскын дэлгэцээс харна уу.<br>Payment received. Thank you!"
            : "Киоск дээр шинэ QR код үүсгээд дахин уншуулна уу.<br>This code has expired or was already used.";
        return "<!doctype html><html lang=\"mn\"><head><meta charset=\"utf-8\">" +
               "<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\"><title>Grill House</title></head>" +
               "<body style=\"margin:0;font-family:system-ui,sans-serif;background:#F7F5F1;color:#1A1A1A;text-align:center\">" +
               "<div style=\"padding:64px 24px\">" +
               $"<div style=\"width:96px;height:96px;line-height:96px;border-radius:50%;margin:0 auto 24px;background:{color};color:#fff;font-size:52px\">{mark}</div>" +
               $"<h1 style=\"font-size:28px;margin:0 0 12px\">{title}</h1>" +
               $"<p style=\"font-size:17px;line-height:1.5;color:#5C5C5C;margin:0\">{text}</p>" +
               "<p style=\"margin-top:40px;font-weight:700\">Grill House</p></div></body></html>";
    }

    private static string LocalAddress()
    {
        try
        {
            using var probe = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            probe.Connect("8.8.8.8", 53);
            if (probe.LocalEndPoint is IPEndPoint local)
                return local.Address.ToString();
        }
        catch (Exception)
        {
        }

        return Dns.GetHostAddresses(Dns.GetHostName())
                   .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a))?.ToString()
               ?? "127.0.0.1";
    }
}
