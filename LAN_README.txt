SERVER PC
  1. Run Rogue.Server (as Administrator on Windows, or once: netsh http add urlacl url=http://+:8080/ user=Everyone).
  2. The server opens the firewall port itself (when run as Administrator). Manual fallback:
     netsh advfirewall firewall add rule name="Rogue" dir=in action=allow protocol=TCP localport=8080
  3. The server prints its IP addresses (e.g. 192.168.1.5:8080).
OTHER PCs
  Run Rogue.Client, type the server IP in the connect window. (Or: Rogue.Client.exe 192.168.1.5)
Different networks: use Radmin VPN / ZeroTier / Tailscale and use the IP it gives you.
