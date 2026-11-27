namespace SequencerLighting.App;

internal static class Program
{
    /// <summary>Signalled by a second launch to ask the running copy to open its panel.</summary>
    public const string ShowPanelEventName = @"Local\SequencerLighting.ShowPanel";

    [STAThread]
    private static void Main(string[] args)
    {
        AppLog.Write($"start {Environment.ProcessPath} {string.Join(' ', args)}");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.Write($"crash: {e.ExceptionObject}");
        Application.ThreadException += (_, e) => AppLog.Write($"UI error: {e.Exception}");
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

        using var single = new Mutex(initiallyOwned: true, @"Local\SequencerLighting", out var isFirst);
        using var showPanel = new EventWaitHandle(false, EventResetMode.AutoReset, ShowPanelEventName);
        if (!isFirst)
        {
            // Already running in the tray: launching again (e.g. from the Start menu) opens its panel.
            if (!args.Contains("--tray", StringComparer.OrdinalIgnoreCase))
            {
                showPanel.Set();
            }

            AppLog.Write("exit: already running");
            return;
        }

        try
        {
            ApplicationConfiguration.Initialize();
            Application.SetColorMode(SystemColorMode.Dark);
            var startHidden = args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
            Application.Run(new TrayContext(startHidden));
            AppLog.Write("exit: normal");
        }
        catch (Exception ex)
        {
            AppLog.Write($"exit: failed to start: {ex}");
            throw;
        }
    }
}
