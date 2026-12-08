using Rogue.Client.Networking;

namespace Rogue.Client.UI;

/// <summary>Small window shown at start-up where the player types the server's address.</summary>
public sealed class ConnectForm : Form
{
    private readonly TextBox _address = new();
    private readonly Label _error = new();

    public ConnectForm()
    {
        Text = "Rogue Multiplayer - Connect";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(380, 150);

        var prompt = new Label
        {
            Text = "Server address (IP or name, optional :port):",
            Left = 16, Top = 16, Width = 348, AutoSize = false
        };

        _address.Left = 16;
        _address.Top = 42;
        _address.Width = 348;
        _address.Text = ServerSettings.LoadSaved();

        var hint = new Label
        {
            Text = "Same computer: localhost    Another computer: its IP, e.g. 192.168.1.5",
            Left = 16, Top = 70, Width = 348, Height = 30,
            ForeColor = SystemColors.GrayText
        };

        _error.Left = 16;
        _error.Top = 100;
        _error.Width = 348;
        _error.ForeColor = Color.Firebrick;

        var connect = new Button { Text = "Connect", Left = 190, Top = 112, Width = 84, DialogResult = DialogResult.None };
        var cancel = new Button { Text = "Cancel", Left = 280, Top = 112, Width = 84, DialogResult = DialogResult.Cancel };
        connect.Click += (_, _) => TryConnect();

        AcceptButton = connect;
        CancelButton = cancel;

        Controls.AddRange(new Control[] { prompt, _address, hint, _error, connect, cancel });
    }

    private void TryConnect()
    {
        if (ServerSettings.TrySet(_address.Text, out string error))
        {
            DialogResult = DialogResult.OK;
            Close();
        }
        else
        {
            _error.Text = error;
        }
    }
}
