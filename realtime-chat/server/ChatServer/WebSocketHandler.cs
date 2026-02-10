using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Collections.Concurrent;

public class WebSocketHandler
{
    private static ConcurrentDictionary<string, WebSocket> _users = new();
    private readonly ChatDb _db = new();

    public async Task Handle(HttpContext ctx, WebSocket socket)
{
    var buffer = new byte[4096];
    string currentUser = null;

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(
                new ArraySegment<byte>(buffer),
                CancellationToken.None
            );

            // 🔴 IMPORTANT: handle close frame
            if (result.MessageType == WebSocketMessageType.Close)
            {
                break;
            }

            var message = Encoding.UTF8.GetString(buffer, 0, result.Count);

            if (string.IsNullOrWhiteSpace(message))
                continue;

            MessageEnvelope envelope;

            try
            {
                envelope = JsonSerializer.Deserialize<MessageEnvelope>(message);
            }
            catch
            {
                await Send(socket, new
                {
                    type = "control",
                    action = "error",
                    payload = new { message = "Invalid JSON" }
                });
                continue;
            }

            // ---- REGISTER ----
            if (envelope.Action == "register")
            {
                var username = envelope.Payload.GetProperty("username").GetString();

                if (string.IsNullOrWhiteSpace(username))
                {
                    await Send(socket, new
                    {
                        type = "control",
                        action = "error",
                        payload = new { message = "Username required" }
                    });
                    continue;
                }

                _users[username] = socket;
                currentUser = username;

                await Send(socket, new
                {
                    type = "control",
                    action = "registered",
                    payload = new { message = $"Registered as {username}" }
                });
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("WebSocket error: " + ex.Message);
    }
    finally
    {
        if (currentUser != null)
            _users.TryRemove(currentUser, out _);

        if (socket.State != WebSocketState.Closed)
            await socket.CloseAsync(
                WebSocketCloseStatus.NormalClosure,
                "Closing",
                CancellationToken.None
            );
    }
}

    private async Task Send(WebSocket ws, object obj)
    {
        var json = JsonSerializer.Serialize(obj);
        var bytes = Encoding.UTF8.GetBytes(json);
        await ws.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
    }
}