using System.Diagnostics;
using System.Security.Principal;

namespace Rogue.Server.Networking;

/// <summary>
/// Opens the game port in Windows Firewall when the server starts, so other computers can connect
/// without manual setup. Needs administrator rights (the rule is created once and reused);
/// on other systems or without rights it only prints what to do.
/// </summary>
public static class FirewallHelper
{
    public static void EnsureInboundRule(int port)
    {
        if (!OperatingSystem.IsWindows())
            return;

        string rule = $"Rogue Multiplayer TCP {port}";

        try
        {
            if (RuleExists(rule))
            {
                Console.WriteLine($"[Firewall] Rule '{rule}' already exists.");
                return;
            }

            if (!IsAdministrator())
            {
                PrintManualHelp(rule, port);
                return;
            }

            int exitCode = RunNetsh($"advfirewall firewall add rule name=\"{rule}\" dir=in action=allow protocol=TCP localport={port}");
            if (exitCode == 0)
                Console.WriteLine($"[Firewall] Opened TCP port {port} (rule '{rule}').");
            else
                PrintManualHelp(rule, port);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[Firewall] Could not configure the firewall automatically: {ex.Message}");
            PrintManualHelp(rule, port);
        }
    }

    private static bool RuleExists(string rule) =>
        RunNetsh($"advfirewall firewall show rule name=\"{rule}\"") == 0;

    private static bool IsAdministrator()
    {
        if (!OperatingSystem.IsWindows())
            return false;

        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    private static int RunNetsh(string arguments)
    {
        var info = new ProcessStartInfo("netsh", arguments)
        {
            CreateNoWindow = true,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        using var process = Process.Start(info)!;
        process.StandardOutput.ReadToEnd();
        process.StandardError.ReadToEnd();
        process.WaitForExit();
        return process.ExitCode;
    }

    private static void PrintManualHelp(string rule, int port)
    {
        Console.WriteLine("[Firewall] Could not open the port automatically (run the server as Administrator).");
        Console.WriteLine($"[Firewall] Or run once, as Administrator:");
        Console.WriteLine($"[Firewall]   netsh advfirewall firewall add rule name=\"{rule}\" dir=in action=allow protocol=TCP localport={port}");
    }
}
