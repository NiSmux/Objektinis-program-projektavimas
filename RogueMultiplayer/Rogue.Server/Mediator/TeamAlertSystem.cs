using Rogue.Server.Game;

namespace Rogue.Server.Mediator;

/// <summary>
/// Colleague: shows a short message above the given players in the client
/// and writes it to the server console.
/// </summary>
public class TeamAlertSystem : TeamComponent
{
    public List<string> History { get; } = new();

    public void Send(IEnumerable<ConnectedClient> targets, string text)
    {
        foreach (var client in targets)
        {
            client.State.DefenseEventText = text;
            client.State.DefenseEventId++;
        }

        History.Add(text);
        Console.WriteLine($"[Team] {text}");
    }
}
