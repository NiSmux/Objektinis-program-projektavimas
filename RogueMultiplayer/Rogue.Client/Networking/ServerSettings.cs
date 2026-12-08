namespace Rogue.Client.Networking;

/// <summary>
/// Which game server the client connects to. The address is typed in the connect window,
/// given as a command-line argument, or read from server.txt (saved from the last session).
/// Accepted forms: "localhost", "192.168.1.5", "192.168.1.5:9000", "ws://host:port/".
/// </summary>
public static class ServerSettings
{
    public const int DefaultPort = 8080;
    public const string DefaultAddress = "localhost";

    private static string FilePath => Path.Combine(AppContext.BaseDirectory, "server.txt");

    /// <summary>The WebSocket address the client connects to.</summary>
    public static Uri Uri { get; private set; } = new($"ws://{DefaultAddress}:{DefaultPort}/");

    /// <summary>Last saved address, or "localhost" when nothing was saved.</summary>
    public static string LoadSaved()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                string text = File.ReadAllText(FilePath).Trim();
                if (text.Length > 0)
                    return text;
            }
        }
        catch (Exception)
        {
            // Reading the saved address is only a convenience.
        }
        return DefaultAddress;
    }

    /// <summary>Validates <paramref name="input"/>; on success makes it the current server and remembers it.</summary>
    public static bool TrySet(string input, out string error)
    {
        if (!TryParse(input, out var uri))
        {
            error = "Enter an address like 192.168.1.5 or 192.168.1.5:8080.";
            return false;
        }

        Uri = uri;
        error = "";

        try
        {
            File.WriteAllText(FilePath, input.Trim());
        }
        catch (Exception)
        {
            // Not being able to remember the address is fine.
        }
        return true;
    }

    private static bool TryParse(string input, out Uri uri)
    {
        uri = null!;
        string text = (input ?? "").Trim();
        if (text.Length == 0)
            return false;

        if (text.StartsWith("ws://", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("wss://", StringComparison.OrdinalIgnoreCase))
        {
            return Uri.TryCreate(text, UriKind.Absolute, out uri!);
        }

        text = text.Replace("http://", "", StringComparison.OrdinalIgnoreCase).TrimEnd('/');

        string host = text;
        int port = DefaultPort;

        int colon = text.LastIndexOf(':');
        if (colon > 0 && text.IndexOf(':') == colon) // exactly one ':' -> host:port
        {
            host = text[..colon];
            if (!int.TryParse(text[(colon + 1)..], out port) || port is < 1 or > 65535)
                return false;
        }

        if (Uri.CheckHostName(host) == UriHostNameType.Unknown)
            return false;

        uri = new UriBuilder("ws", host, port).Uri;
        return true;
    }
}
