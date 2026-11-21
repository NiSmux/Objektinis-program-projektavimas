using System.Net.WebSockets;
using System.Collections.Concurrent;
using Rogue.Server.Game;

namespace Rogue.Server.Iterators;

public class ConnectedClientIterator : IGameIterator<ConnectedClient>
{
    private readonly ConnectedClient[] _clients;
    private int _position;

    public ConnectedClientIterator(
        ConcurrentDictionary<WebSocket, ConnectedClient> clients)
    {
        _clients = clients.Values.ToArray();
        _position = 0;
    }

    public bool HasNext()
    {
        return _position < _clients.Length;
    }

    public ConnectedClient Next()
    {
        if (!HasNext())
            throw new InvalidOperationException("No more clients.");

        return _clients[_position++];
    }
}
