using System.Runtime.InteropServices;
using SequencerLighting.Core.Keys;

namespace SequencerLighting.App;

/// <summary>Sends synthetic key presses and text with SendInput.</summary>
internal static class KeyInjector
{
    private const uint InputKeyboard = 1;
    private const uint KeyeventfExtendedKey = 0x0001;
    private const uint KeyeventfKeyUp = 0x0002;
    private const uint KeyeventfUnicode = 0x0004;

    /// <summary>Marks our own injected input so the hook can ignore it.</summary>
    public static readonly nint Signature = 0x5E9C_0001;

    public static void Send(IReadOnlyList<KeyStroke> strokes) =>
        Dispatch(strokes.Select(s => Key((ushort)s.Vk, 0,
            (s.Up ? KeyeventfKeyUp : 0) | (s.Extended ? KeyeventfExtendedKey : 0))).ToArray());

    public static void Type(string text)
    {
        var inputs = new List<Input>(text.Length * 2);
        foreach (var ch in text.Replace("\r\n", "\n"))
        {
            if (ch == '\n')
            {
                inputs.Add(Key(0x0D, 0, 0));
                inputs.Add(Key(0x0D, 0, KeyeventfKeyUp));
                continue;
            }

            inputs.Add(Key(0, ch, KeyeventfUnicode));
            inputs.Add(Key(0, ch, KeyeventfUnicode | KeyeventfKeyUp));
        }

        Dispatch(inputs.ToArray());
    }

    private static Input Key(ushort vk, ushort scan, uint flags) => new()
    {
        Type = InputKeyboard,
        Data = new InputUnion { Keyboard = new KeybdInput { Vk = vk, Scan = (char)scan, Flags = flags, ExtraInfo = Signature } },
    };

    private static void Dispatch(Input[] inputs)
    {
        if (inputs.Length == 0)
        {
            return;
        }

        var sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<Input>());
        if (sent != inputs.Length)
        {
            throw new InvalidOperationException(
                $"Windows accepted {sent} of {inputs.Length} key events (error {Marshal.GetLastWin32Error()}).");
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        [FieldOffset(0)]
        public KeybdInput Keyboard;

        [FieldOffset(0)]
        public MouseInput Mouse; // sizes the union correctly
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeybdInput
    {
        public ushort Vk;
        public char Scan;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MouseInput
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, Input[] inputs, int size);
}
