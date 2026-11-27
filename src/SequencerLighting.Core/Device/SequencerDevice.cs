using System.Runtime.Versioning;
using Microsoft.Win32.SafeHandles;
using SequencerLighting.Core.Protocol;

namespace SequencerLighting.Core.Device;

/// <summary>
/// Sends packets to the OMEN Sequencer's lighting interface (VID 03F0, PID 1F41, mi_02) and reads
/// the keyboard's accept/reject reply to each one.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class SequencerDevice : IDisposable
{
    public const ushort VendorId = 0x03F0;
    public const ushort ProductId = 0x1F41;
    private const string InterfaceTag = "mi_02";
    private const uint FileFlagOverlapped = 0x40000000;

    /// <summary>Replies arrive in 2-8 ms; this leaves plenty of headroom.</summary>
    public static readonly TimeSpan ReplyTimeout = TimeSpan.FromMilliseconds(300);

    private readonly SafeFileHandle _handle;
    private readonly FileStream _stream;
    private readonly byte[] _input;
    private readonly object _gate = new();

    private SequencerDevice(string path, SafeFileHandle handle, int outputReportLength, int inputReportLength)
    {
        Path = path;
        _handle = handle;
        OutputReportLength = outputReportLength;
        _input = new byte[Math.Max(inputReportLength, Packets.PacketSize + 1)];
        _stream = new FileStream(handle, FileAccess.ReadWrite, bufferSize: 0, isAsync: true);
    }

    public string Path { get; }

    public int OutputReportLength { get; }

    /// <summary>Finds and opens the keyboard's lighting interface, or returns null if it is not connected.</summary>
    public static SequencerDevice? TryOpen()
    {
        foreach (var path in HidNative.EnumerateHidPaths())
        {
            if (!path.Contains("vid_03f0&pid_1f41", StringComparison.OrdinalIgnoreCase) ||
                !path.Contains(InterfaceTag, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var handle = HidNative.CreateFile(
                path, HidNative.GenericRead | HidNative.GenericWrite, HidNative.FileShareReadWrite, 0,
                HidNative.OpenExisting, FileFlagOverlapped, 0);
            if (handle.IsInvalid)
            {
                handle.Dispose();
                continue;
            }

            var attributes = new HidNative.HiddAttributes { Size = System.Runtime.InteropServices.Marshal.SizeOf<HidNative.HiddAttributes>() };
            if (!HidNative.HidD_GetAttributes(handle, ref attributes) ||
                attributes.VendorId != VendorId || attributes.ProductId != ProductId)
            {
                handle.Dispose();
                continue;
            }

            var (output, input) = ReadReportLengths(handle);
            if (output < Packets.PacketSize + 1)
            {
                // Not the collection that accepts lighting commands.
                handle.Dispose();
                continue;
            }

            return new SequencerDevice(path, handle, output, input);
        }

        return null;
    }

    /// <summary>Writes one packet and waits for the keyboard's reply to it.</summary>
    /// <exception cref="IOException">The keyboard was unplugged or the write failed.</exception>
    public ReplyStatus Send(byte[] packet)
    {
        var report = Packets.ToReport(packet);
        if (report.Length < OutputReportLength)
        {
            Array.Resize(ref report, OutputReportLength);
        }

        lock (_gate)
        {
            _stream.WriteAsync(report).AsTask().GetAwaiter().GetResult();
            return WaitForReply(packet);
        }
    }

    /// <summary>Sends a state query and returns the 64-byte reply, or null if the keyboard didn't answer.</summary>
    /// <exception cref="IOException">The keyboard was unplugged or the write failed.</exception>
    public byte[]? Query(byte index)
    {
        var packet = Packets.Query(index);
        var report = Packets.ToReport(packet);
        if (report.Length < OutputReportLength)
        {
            Array.Resize(ref report, OutputReportLength);
        }

        lock (_gate)
        {
            _stream.WriteAsync(report).AsTask().GetAwaiter().GetResult();
            using var timeout = new CancellationTokenSource(ReplyTimeout);
            try
            {
                while (true)
                {
                    _stream.ReadAsync(_input, timeout.Token).AsTask().GetAwaiter().GetResult();
                    if (_input[1] == packet[0] && _input[2] == index)
                    {
                        return _input[1..(Packets.PacketSize + 1)];
                    }
                }
            }
            catch (OperationCanceledException)
            {
                return null;
            }
        }
    }

    public void Dispose()
    {
        _stream.Dispose();
        _handle.Dispose();
    }

    private ReplyStatus WaitForReply(byte[] packet)
    {
        using var timeout = new CancellationTokenSource(ReplyTimeout);
        try
        {
            while (true)
            {
                _stream.ReadAsync(_input, timeout.Token).AsTask().GetAwaiter().GetResult();
                if (Reply.Classify(packet, _input) is { } status)
                {
                    return status;
                }

                // Some other input report (or a late reply to an earlier command); keep reading.
            }
        }
        catch (OperationCanceledException)
        {
            return ReplyStatus.NoReply;
        }
    }

    private static (int Output, int Input) ReadReportLengths(SafeFileHandle handle)
    {
        if (!HidNative.HidD_GetPreparsedData(handle, out var preparsed))
        {
            return (0, 0);
        }

        try
        {
            var caps = new HidNative.HidpCaps { Reserved = new ushort[17] };
            return HidNative.HidP_GetCaps(preparsed, ref caps) == 0x00110000
                ? (caps.OutputReportByteLength, caps.InputReportByteLength)
                : (0, 0);
        }
        finally
        {
            HidNative.HidD_FreePreparsedData(preparsed);
        }
    }
}
