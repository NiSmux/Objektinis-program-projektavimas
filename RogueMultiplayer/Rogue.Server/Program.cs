using Rogue.Server.Adapter;
using Rogue.Server.Bridge;
using Rogue.Server.Builder;
using Rogue.Server.Combat;
using Rogue.Server.Composite;
using Rogue.Server.Enemies;
using Rogue.Server.Game;
using Rogue.Server.Interpreter;
using Rogue.Server.Map;
using Rogue.Server.Mediator;
using Rogue.Server.Memento;
using Rogue.Server.Networking;
using Rogue.Server.Observer;
using Rogue.Server.Progression;
using Rogue.Server.Proxy;
using Rogue.Server.Strategy;
using Rogue.Server.Visitor;
using Rogue.Shared.Packets;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

if (args.Contains("--flyweight-demo"))
{
    FlyweightDemo.Run();
    return;
}

if (args.Contains("--mediator-demo"))
{
    MediatorDemo.Run();
    return;
}

if (args.Contains("--memento-demo"))
{
    MementoDemo.Run();
    return;
}

if (args.Contains("--strategy-demo"))
{
    StrategyDemo.Run();
    return;
}

if (args.Contains("--prototype-demo"))
{
    PrototypeDemo.Run();
    return;
}

if (args.Contains("--builder-demo"))
{
    BuilderDemo.Run();
    return;
}

if (args.Contains("--bridge-demo"))
{
    BridgeDemo.Run();
    return;
}

if (args.Contains("--adapter-demo"))
{
    AdapterDemo.Run();
    return;
}

if (args.Contains("--proxy-demo"))
{
    ProxyDemo.Run();
    return;
}

if (args.Contains("--composite-demo"))
{
    CompositeDemo.Run();
    return;
}

if (args.Contains("--visitor-demo"))
{
    VisitorDemo.Run();
    return;
}


GameServer server = new();

// Attach persistent server-side observers (Observer pattern)
server.Attach(new ServerMetricsObserver(reportIntervalTicks: 100));
server.Attach(new CombatLogObserver());

// Port can be changed with:  Rogue.Server --port 9000
int port = 8080;
int portIndex = Array.IndexOf(args, "--port");
if (portIndex >= 0 && portIndex + 1 < args.Length && int.TryParse(args[portIndex + 1], out int customPort))
    port = customPort;

// "+" = listen on every network interface, so players on other computers can connect.
// On Windows this needs administrator rights (or a one-time "netsh http add urlacl");
// without them we fall back to localhost so the game still works on this PC.
HttpListener listener = new();
bool acceptsRemotePlayers = true;
try
{
    listener.Prefixes.Add($"http://+:{port}/");
    listener.Start();
}
catch (HttpListenerException ex)
{
    Console.WriteLine($"[Server] Cannot listen on the network ({ex.Message}).");
    Console.WriteLine("[Server] Falling back to localhost: only this computer can connect.");
    Console.WriteLine($"[Server] To allow other computers, run this server as Administrator, or once run (as Administrator):");
    Console.WriteLine($"[Server]   netsh http add urlacl url=http://+:{port}/ user=Everyone");

    listener = new HttpListener();
    listener.Prefixes.Add($"http://localhost:{port}/");
    listener.Start();
    acceptsRemotePlayers = false;
}

Console.WriteLine($"Server running on port {port}");
if (acceptsRemotePlayers)
{
    FirewallHelper.EnsureInboundRule(port);

    Console.WriteLine("Players on other computers connect to one of these addresses:");
    foreach (var address in NetworkInterface.GetAllNetworkInterfaces()
                 .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                             n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                 .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                 .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork)
                 .Select(a => a.Address))
    {
        Console.WriteLine($"  {address}:{port}");
    }
}

// Interpreter: admin commands typed into this console window.
new AdminConsole(server).Start();

// Background game loop: tick the spawner at ~20 ups and notify observers.
_ = GameLoop();

while (true)
{
    var context = await listener.GetContextAsync();

    var socket =
        (await context.AcceptWebSocketAsync(null)).WebSocket;

    _ = HandleClient(socket);
}

async Task GameLoop()
{
    float tickRate = GameSettings.Instance.TickRate;
    var delay = TimeSpan.FromSeconds(tickRate);

    while (true)
    {
        try
        {
            server.Tick(tickRate);

            if (server.Clients.Count > 0)
                await server.NotifyAsync();
        }
        catch (Exception ex)
        {
            // Never let the game loop die silently (it is started fire-and-forget).
            Console.WriteLine($"[Server] Game loop error: {ex}");
        }

        await Task.Delay(delay);
    }
}

async Task HandleClient(WebSocket socket)
{
    var player = server.AddPlayer(socket);
    var client = server.Clients[socket];

    // Create and attach observer for this player's network session (Observer pattern)
    var sessionObserver = new PlayerSessionObserver(socket, client);
    server.Attach(sessionObserver);

    Console.WriteLine($"Player {player.Id} joined");

    // Immediately notify all observers of the new player's arrival
    await server.NotifyAsync();

    byte[] buffer = new byte[1024];

    try
    {
        while (socket.State == WebSocketState.Open)
        {
            var result = await socket.ReceiveAsync(buffer, CancellationToken.None);
            if (result.MessageType == WebSocketMessageType.Close)
                break;

            string json = Encoding.UTF8.GetString(buffer, 0, result.Count);
            MovePacket? move;
            try
            {
                using (var doc = JsonDocument.Parse(json))
                {
                    if (doc.RootElement.TryGetProperty("UpgradeType", out var upgradeProp))
                    {
                        string? upgradeType = upgradeProp.GetString();
                        if (!string.IsNullOrEmpty(upgradeType))
                        {
                            server.EnqueueAction(() =>
                            {
                                if (server.UpgradeWeapon(socket, upgradeType))
                                {
                                    _ = server.NotifyAsync();
                                }
                            });
                        }
                        continue;
                    }
                }

                move = JsonSerializer.Deserialize<MovePacket>(json);
            }
            catch (JsonException ex)
            {
                // A bad packet must not disconnect the player.
                Console.WriteLine($"[Server] Player {player.Id} sent invalid JSON: {ex.Message}");
                continue;
            }

            if (move == null) continue;

            // Dead players wait for the checkpoint respawn.
            if (player.Health <= 0f) continue;

            player.X = move.X;
            player.Y = move.Y;

            // Preserve last facing if client stopped moving (dx=0, dy=0)
            if (move.FacingDx != 0f || move.FacingDy != 0f)
            {
                player.FacingDx = move.FacingDx;
                player.FacingDy = move.FacingDy;
            }

            await server.NotifyAsync();
        }
    }
    catch (WebSocketException)
    {
        // Connection dropped abnormally; fall through to cleanup below.
    }
    catch (Exception ex)
    {
        // Log the real reason instead of silently dropping the player.
        Console.WriteLine($"[Server] Player {player.Id} handler error: {ex}");
    }
    finally
    {
        // Detach observer and clean up session (Observer pattern)
        server.Detach(sessionObserver);
        server.RemovePlayer(socket);
        Console.WriteLine($"Player {player.Id} left");

        // Notify remaining observers that player left
        await server.NotifyAsync();
    }
}