using SequencerLighting.Core;

namespace SequencerLighting.App;

/// <summary>Tray icon that owns the app's lifetime; the panel window is created on demand.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private readonly LightingService _service;
    private readonly NotifyIcon _tray;
    private readonly SpecialKeyService _keys;
    private MainForm? _form;

    public TrayContext(bool startHidden)
    {
        _service = new LightingService(ProfileStore.Load());

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open panel", null, (_, _) => ShowPanel());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Lighting on", null, (_, _) => SetMode(_service.Profile.Mode == LightingMode.Off ? LightingMode.Effect : _service.Profile.Mode));
        menu.Items.Add("Lighting off", null, (_, _) => SetMode(LightingMode.Off));
        menu.Items.Add("Re-apply", null, (_, _) => _service.Reapply());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = UiTheme.CreateIcon(),
            Text = "Sequencer Lighting",
            ContextMenuStrip = menu,
            Visible = true,
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                ShowPanel();
            }
        };

        // When the panel is hidden (tray toggles, re-apply on wake/plug-in), surface problems as a toast.
        // The menu strip is a Control, so a WinForms synchronization context exists by now.
        var ui = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _service.StatusChanged += (_, _) => ui.Post(_ =>
        {
            var problem = _service.LastProblem;
            if (problem is not null && (_form is null || _form.IsDisposed || !_form.Visible))
            {
                _tray.ShowBalloonTip(5000, "Sequencer Lighting", problem, ToolTipIcon.Warning);
            }
        }, null);

        _keys = new SpecialKeyService(_service);
        _keys.Problem += (_, message) => ui.Post(_ =>
            _tray.ShowBalloonTip(5000, "Sequencer keys", message, ToolTipIcon.Warning), null);

        var showRequests = new Thread(() =>
        {
            using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowPanelEventName);
            while (signal.WaitOne())
            {
                ui.Post(_ => ShowPanel(), null);
            }
        }) { IsBackground = true, Name = "Show panel requests" };
        showRequests.Start();

        if (!startHidden)
        {
            ShowPanel();
        }
    }

    protected override void ExitThreadCore()
    {
        _keys.Dispose();
        _tray.Visible = false;
        _tray.Dispose();
        _form?.Dispose();
        _service.Dispose();
        base.ExitThreadCore();
    }

    private void ShowPanel()
    {
        if (_form is null || _form.IsDisposed)
        {
            _form = new MainForm(_service);
        }

        _form.Show();
        if (_form.WindowState == FormWindowState.Minimized)
        {
            _form.WindowState = FormWindowState.Normal;
        }

        _form.Activate();
    }

    private void SetMode(LightingMode mode)
    {
        var p = LightingProfile.FromJson(_service.Profile.ToJson());
        p.Mode = mode;
        _service.Apply(p);
        if (_form is not null && !_form.IsDisposed)
        {
            // Rebuild the panel so it shows the new mode.
            var visible = _form.Visible;
            _form.Dispose();
            _form = null;
            if (visible)
            {
                ShowPanel();
            }
        }
    }
}
