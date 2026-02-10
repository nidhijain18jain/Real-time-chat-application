using System.Net.WebSockets;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

/* ✅ REQUIRED FOR CROSS-ORIGIN WS */
builder.Services.AddCors();

var app = builder.Build();

/* ✅ ORDER MATTERS */
app.UseCors(policy =>
    policy
        .AllowAnyHeader()
        .AllowAnyMethod()
        .SetIsOriginAllowed(_ => true)
        .AllowCredentials()
);

app.UseWebSockets();

app.Map("/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var socket = await context.WebSockets.AcceptWebSocketAsync();
    Console.WriteLine("✅ WebSocket connected");

    var buffer = new byte[4096];

    while (socket.State == WebSocketState.Open)
    {
        var result = await socket.ReceiveAsync(
            new ArraySegment<byte>(buffer),
            CancellationToken.None
        );

        if (result.MessageType == WebSocketMessageType.Close)
            break;

        await socket.SendAsync(
            Encoding.UTF8.GetBytes("ACK"),
            WebSocketMessageType.Text,
            true,
            CancellationToken.None
        );
    }
});

app.Run("http://localhost:5195");