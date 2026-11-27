using Microsoft.Win32;
using SequencerLighting.Core;
using SequencerLighting.Core.Device;
using SequencerLighting.Core.Keys;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.App;

/// <summary>
/// Owns the keyboard connection and applies the current profile. Applies are coalesced on a
/// background worker so dragging a slider never blocks the UI or floods the keyboard.
/// </summary>
internal sealed class LightingService : IDisposable
{
    private readonly object _gate = new();
    private readonly AutoResetEvent _wake = new(false);
    private readonly Thread _worker;
    private readonly System.Threading.Timer _reconnect;
    private SequencerDevice? _device;
    private LightingProfile? _pending;
    private volatile bool _disposed;

    public LightingService(LightingProfile profile)
    {
        Profile = profile;
        _worker = new Thread(Run) { IsBackground = true, Name = "Lighting writer" };
        _worker.Start();
        _reconnect = new System.Threading.Timer(_ => EnsureConnected(applyOnConnect: true), null, 0, 3000);
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
    }

    public event EventHandler? StatusChanged;

    public LightingProfile Profile { get; private set; }

    public bool IsConnected
    {
        get
        {
            lock (_gate)
            {
                return _device is not null;
            }
        }
    }

    /// <summary>What went wrong with the last apply (rejected, no reply, write error), or null.</summary>
    public string? LastProblem { get; private set; }

    /// <summary>Saves the profile and queues it for the keyboard.</summary>
    public void Apply(LightingProfile profile)
    {
        Profile = profile;
        ProfileStore.Save(profile);
        Queue(profile);
    }

    public void Reapply() => Queue(Profile);

    /// <summary>Shows a profile on the keyboard without saving it (live colour picking).</summary>
    public void Preview(LightingProfile profile) => Queue(profile);

    /// <summary>Saves new key bindings. They take effect on the next key press; lighting is not re-sent.</summary>
    public void SaveBindings(Dictionary<SpecialKey, KeyAction> bindings)
    {
        var p = LightingProfile.FromJson(Profile.ToJson());
        p.KeyBindings = new Dictionary<SpecialKey, KeyAction>(bindings);
        Profile = p;
        ProfileStore.Save(p);
    }

    /// <summary>Asks the keyboard which special key (P1-P5, OMEN) sent the last F24.</summary>
    public SpecialKey? ReadSpecialKey()
    {
        var reply = EnsureConnected(applyOnConnect: false)?.Query(Packets.QueryKeyEvent);
        return reply is null ? null : SpecialKeys.FromQueryReply(reply);
    }

    /// <summary>Lets the keyboard report the next special key.</summary>
    public void ClearSpecialKey() => EnsureConnected(applyOnConnect: false)?.Send(Packets.ClearKeyEvent());

    public void Dispose()
    {
        _disposed = true;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _reconnect.Dispose();
        _wake.Set();
        _worker.Join(1000);
        lock (_gate)
        {
            _device?.Dispose();
            _device = null;
        }
    }

    private void Queue(LightingProfile profile)
    {
        lock (_gate)
        {
            _pending = profile;
        }

        _wake.Set();
    }

    private void Run()
    {
        while (!_disposed)
        {
            _wake.WaitOne();
            LightingProfile? next;
            lock (_gate)
            {
                next = _pending;
                _pending = null;
            }

            if (next is not null && !_disposed)
            {
                Send(next);
            }
        }
    }

    private void Send(LightingProfile profile)
    {
        var device = EnsureConnected(applyOnConnect: false);
        if (device is null)
        {
            return;
        }

        try
        {
            string? problem = null;
            foreach (var packet in LightingCommands.For(profile))
            {
                // Send waits for the keyboard's reply, so packets are naturally paced.
                var status = device.Send(packet);
                if (status != ReplyStatus.Accepted && problem is null)
                {
                    problem = status == ReplyStatus.Rejected
                        ? $"The keyboard rejected {Reply.Describe(packet)}"
                        : $"The keyboard didn't answer {Reply.Describe(packet)}";
                }
            }

            SetProblem(problem);
        }
        catch (IOException ex)
        {
            SetProblem(ex.Message);
            Disconnect();
        }
    }

    private SequencerDevice? EnsureConnected(bool applyOnConnect)
    {
        if (_disposed)
        {
            return null;
        }

        SequencerDevice? device;
        var connected = false;
        lock (_gate)
        {
            if (_device is null)
            {
                _device = SequencerDevice.TryOpen();
                connected = _device is not null;
            }

            device = _device;
        }

        if (connected)
        {
            StatusChanged?.Invoke(this, EventArgs.Empty);
            if (applyOnConnect)
            {
                Reapply();
            }
        }

        return device;
    }

    private void SetProblem(string? problem)
    {
        if (problem == LastProblem)
        {
            return;
        }

        LastProblem = problem;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Disconnect()
    {
        lock (_gate)
        {
            _device?.Dispose();
            _device = null;
        }

        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
        {
            // The keyboard can come back from sleep with its own default lighting.
            Disconnect();
            EnsureConnected(applyOnConnect: true);
        }
    }
}
