namespace SequencerLighting.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        using var single = new Mutex(initiallyOwned: true, @"Local\SequencerLighting", out var isFirst);
        if (!isFirst)
        {
            // Already running in the tray.
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.SetColorMode(SystemColorMode.Dark);
        var startHidden = args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
        Application.Run(new TrayContext(startHidden));
    }
}
