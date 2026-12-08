using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using Rogue.Shared.Packets;

namespace Rogue.Client.Networking;

public class NetworkClient
{
    private readonly ClientWebSocket socket = new();

    public event Action<GameStatePacket>? GameStateReceived;

    public async Task ConnectAsync()
    {
        // The address comes from ServerSettings (typed in the connect window, passed as an
        // argument or saved in server.txt). A timeout stops a wrong IP from hanging forever.
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        await socket.ConnectAsync(ServerSettings.Uri, timeout.Token);

        _ = ReceiveLoop();
    }

    private readonly SemaphoreSlim sendLock = new(1, 1);

    public async Task SendMoveAsync(float x, float y, float facingDx = 0f, float facingDy = 0f)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new MovePacket
        {
            X = x,
            Y = y,
            FacingDx = facingDx,
            FacingDy = facingDy
        }));
        await sendLock.WaitAsync();
        try
        {
            if (socket.State == WebSocketState.Open)
            {
                await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        finally
        {
            sendLock.Release();
        }
    }

    public async Task SendUpgradeAsync(string upgradeType)
    {
        var bytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new UpgradePacket
        {
            UpgradeType = upgradeType
        }));
        await sendLock.WaitAsync();
        try
        {
            if (socket.State == WebSocketState.Open)
            {
                await socket.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None);
            }
        }
        finally
        {
            sendLock.Release();
        }
    }

    private async Task ReceiveLoop()
    {
        byte[] buffer = new byte[8192];

        try
        {
            while (socket.State == WebSocketState.Open)
            {
                using var ms = new MemoryStream();
                WebSocketReceiveResult result;

                do
                {
                    result = await socket.ReceiveAsync(buffer, CancellationToken.None);

                    if (result.MessageType == WebSocketMessageType.Close)
                        return;

                    ms.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);

                string json = Encoding.UTF8.GetString(ms.ToArray());

                GameStatePacket? packet =
                    JsonSerializer.Deserialize<GameStatePacket>(json);

                if (packet != null)
                {
                    GameStateReceived?.Invoke(packet);
                }
            }
        }
        catch (WebSocketException)
        {
            Console.WriteLine("WebSocket connection lost.");
        }
    }
}
