using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using SequencerLighting.Core.Keys;
using Shortcut = SequencerLighting.Core.Keys.Shortcut;

namespace SequencerLighting.App;

/// <summary>
/// Makes P1-P5 and the OMEN key do what the profile says. The keyboard sends F24 for all of them;
/// a low-level hook swallows F24, asks the keyboard which key it was, and runs the bound action.
/// Must be created on a thread with a message loop (the UI thread).
/// </summary>
internal sealed class SpecialKeyService : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyDown = 0x100;
    private const int WmSysKeyDown = 0x104;
    private const int LlkhfInjected = 0x10;

    private readonly LightingService _lighting;
    private readonly HookProc _proc;
    private readonly nint _hook;
    private readonly BlockingCollection<bool> _events = new(); // true = key down, false = key up
    private readonly Thread _worker;

    public SpecialKeyService(LightingService lighting)
    {
        _lighting = lighting;
        _proc = OnKey;
        _hook = SetWindowsHookEx(WhKeyboardLl, _proc, GetModuleHandle(null), 0);
        if (_hook == 0)
        {
            throw new InvalidOperationException($"Couldn't install the keyboard hook (error {Marshal.GetLastWin32Error()}).");
        }

        _worker = new Thread(Run) { IsBackground = true, Name = "Special keys" };
        _worker.Start();
    }

    /// <summary>Raised (on the worker thread) when a bound action fails.</summary>
    public event EventHandler<string>? Problem;

    public void Dispose()
    {
        UnhookWindowsHookEx(_hook);
        _events.CompleteAdding();
        _worker.Join(1000);
    }

    private nint OnKey(int code, nint wParam, nint lParam)
    {
        if (code >= 0)
        {
            var vk = Marshal.ReadInt32(lParam);
            var flags = Marshal.ReadInt32(lParam, 8);
            var injected = (flags & LlkhfInjected) != 0;
            if (vk == SpecialKeys.VkF24 && !injected && !_events.IsAddingCompleted)
            {
                var down = (int)wParam is WmKeyDown or WmSysKeyDown;
                _events.Add(down);
                return 1; // swallow F24 so nothing else (including OMEN Gaming Hub) acts on it
            }
        }

        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    private void Run()
    {
        foreach (var down in _events.GetConsumingEnumerable())
        {
            try
            {
                if (down)
                {
                    var key = _lighting.ReadSpecialKey();
                    if (key is not null)
                    {
                        Perform(key.Value, _lighting.Profile.KeyBindings.GetValueOrDefault(key.Value, KeyAction.None));
                    }
                }
                else
                {
                    _lighting.ClearSpecialKey();
                }
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                Problem?.Invoke(this, ex.Message);
            }
        }
    }

    private void Perform(SpecialKey key, KeyAction action)
    {
        switch (action.Kind)
        {
            case KeyActionKind.Shortcut when Shortcut.TryParse(action.Shortcut) is { } vks:
                KeyInjector.Send(Shortcut.Strokes(vks));
                break;
            case KeyActionKind.Shortcut:
                Problem?.Invoke(this, $"{SpecialKeys.DisplayName(key)}: '{action.Shortcut}' isn't a valid shortcut");
                break;
            case KeyActionKind.Text when action.Text.Length > 0:
                KeyInjector.Type(action.Text);
                break;
            case KeyActionKind.Launch when action.Target.Length > 0:
                Process.Start(new ProcessStartInfo(action.Target) { UseShellExecute = true });
                break;
        }
    }

    private delegate nint HookProc(int code, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int id, HookProc proc, nint module, uint threadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? name);
}
