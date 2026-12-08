namespace Rogue.Client
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // Server address: first command-line argument, otherwise ask the player.
            string? argument = args.FirstOrDefault(a => !a.StartsWith('-'));
            if (argument == null || !Networking.ServerSettings.TrySet(argument, out _))
            {
                using var connect = new UI.ConnectForm();
                if (connect.ShowDialog() != DialogResult.OK)
                    return;
            }

            Application.Run(new GameForm());
        }
    }
}