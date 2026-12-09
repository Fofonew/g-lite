using System;
using System.Linq;
using System.Runtime.InteropServices;

class MicrophoneCapture : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Format { public short Tag, Channels; public int Rate, Bytes; public short Align, Bits, Extra; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Caps
    {
        public short Mid, Pid;
        public int Driver;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        public int Formats;
        public short Channels, Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public IntPtr Data; public int Length, Recorded; public IntPtr User;
        public int Flags, Loops; public IntPtr Next, Reserved;
    }

    [DllImport("winmm.dll")] static extern int waveInGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] static extern int waveInGetDevCapsW(IntPtr id, ref Caps caps, int size);
    [DllImport("winmm.dll")]
    static extern int waveInOpen(out IntPtr waveIn, IntPtr id, ref Format format, IntPtr callback, IntPtr instance, int flags);
    [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr waveIn, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr waveIn, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr waveIn, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInStart(IntPtr waveIn);
    [DllImport("winmm.dll")] static extern int waveInReset(IntPtr waveIn);
    [DllImport("winmm.dll")] static extern int waveInClose(IntPtr waveIn);

    static readonly int Size = Marshal.SizeOf(typeof(Header));
    static readonly int FlagsAt = (int)Marshal.OffsetOf(typeof(Header), "Flags");
    static readonly int RecordedAt = (int)Marshal.OffsetOf(typeof(Header), "Recorded");
    IntPtr handle;
    readonly IntPtr[] headers;
    short[] samples = new short[0];

    public static int Find(string name)
    {
        if (string.IsNullOrEmpty(name)) return -1;
        var part = name.Substring(0, Math.Min(name.Length, 16));
        for (int i = 0; i < waveInGetNumDevs(); i++)
        {
            var caps = new Caps();
            if (waveInGetDevCapsW((IntPtr)i, ref caps, Marshal.SizeOf(typeof(Caps))) == 0 && caps.Name != null
                && caps.Name.IndexOf(part, StringComparison.OrdinalIgnoreCase) >= 0)
                return i;
        }
        return -1;
    }

    public MicrophoneCapture(int device) : this(device, 2, 48000) { }

    // device -1: Windows' default microphone (WAVE_MAPPER). 48 kHz mono, 16 bits: bufferBytes 4800 is 50 ms.
    public MicrophoneCapture(int device, int buffers, int bufferBytes)
    {
        var format = new Format { Tag = 1, Channels = 1, Rate = 48000, Bits = 16, Align = 2, Bytes = 96000 };
        var id = (IntPtr)device;
        int result = waveInOpen(out handle, id, ref format, IntPtr.Zero, IntPtr.Zero, 0);
        if (result != 0) throw new InvalidOperationException("Couldn't open the microphone (error " + result + ")");
        headers = new IntPtr[buffers];
        for (int i = 0; i < headers.Length; i++)
        {
            headers[i] = Marshal.AllocHGlobal(Size);
            Marshal.StructureToPtr(new Header { Data = Marshal.AllocHGlobal(bufferBytes), Length = bufferBytes }, headers[i], false);
            waveInPrepareHeader(handle, headers[i], Size);
            waveInAddBuffer(handle, headers[i], Size);
        }
        waveInStart(handle);
    }

    // The loudest of the buffers recorded since the last call, as its RMS in dB below full scale, and the buffers queued again;
    // null when none was recorded.
    public double? Loudest()
    {
        double? loudest = null;
        foreach (var header in headers)
        {
            int flags = Marshal.ReadInt32(header, FlagsAt);
            if ((flags & 1) == 0) continue;
            int count = Marshal.ReadInt32(header, RecordedAt) / 2;
            if (samples.Length < count) samples = new short[count];
            Marshal.Copy(Marshal.ReadIntPtr(header), samples, 0, count);
            double sum = 0;
            for (int i = 0; i < count; i++) sum += (double)samples[i] * samples[i];
            double decibels = count == 0 ? -100 : 10 * Math.Log10(sum / count / (32768.0 * 32768.0) + 1e-10);
            if (loudest == null || decibels > loudest) loudest = decibels;
            Marshal.WriteInt32(header, FlagsAt, flags & ~1);
            waveInAddBuffer(handle, header, Size);
        }
        return loudest;
    }

    public void RequeueBuffers()
    {
        foreach (var header in headers)
        {
            int flags = Marshal.ReadInt32(header, FlagsAt);
            if ((flags & 1) == 0) continue;
            Marshal.WriteInt32(header, FlagsAt, flags & ~1);
            waveInAddBuffer(handle, header, Size);
        }
    }

    public void Dispose()
    {
        if (handle == IntPtr.Zero) return;
        waveInReset(handle);
        foreach (var header in headers)
        {
            waveInUnprepareHeader(handle, header, Size);
            Marshal.FreeHGlobal(((Header)Marshal.PtrToStructure(header, typeof(Header))).Data);
            Marshal.FreeHGlobal(header);
        }
        waveInClose(handle);
        handle = IntPtr.Zero;
    }
}

class HeadsetSettings
{
    public int Sidetone, AutoOffMinutes = -1;
    // The equalizer's bands in dB, null without one. In a preset after a second comma, space-separated (older presets have none).
    public int[] Bands;

    public HeadsetSettings Clone()
    {
        var copy = (HeadsetSettings)MemberwiseClone();
        if (Bands != null) copy.Bands = (int[])Bands.Clone();
        return copy;
    }

    public bool SameBands(HeadsetSettings other)
    {
        return Bands == null ? other.Bands == null : other.Bands != null && Bands.SequenceEqual(other.Bands);
    }

    public string ToText()
    {
        return Sidetone + "," + AutoOffMinutes + (Bands == null ? "" : "," + string.Join(" ", Bands));
    }

    public static HeadsetSettings FromText(string text)
    {
        var parts = text.Split(',');
        if (parts.Length != 2 && parts.Length != 3) throw new FormatException();
        return new HeadsetSettings
        {
            Sidetone = int.Parse(parts[0]), AutoOffMinutes = int.Parse(parts[1]),
            Bands = parts.Length == 3 ? parts[2].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray() : null
        };
    }
}

static class HeadsetProtocol
{
    public static readonly int[] OffMinutes = { 0, 5, 10, 15, 30, 60, 90 };

    public class State
    {
        public bool HasSidetone, HasOff, Charging;
        public int Millivolts;
        public HeadsetSettings Set = new HeadsetSettings();
        // The equalizer (0x8310), when the headset has one: each band's frequency in Hz, and the most dB a band goes up or down.
        public int[] Frequencies;
        public int Range;
        // The equalizer refused persistence 1 (error 02) and took 2, as the G733's does (oma-logitech): it's written with 2 only.
        // RefusedDrag: it refused 0, so nothing is written while a band is dragged. Set by SetEqualizer on the device queue.
        public bool StoredOnly, RefusedDrag;
    }

    public static State Read(Hidpp hidpp, bool autoOff)
    {
        var state = new State();
        try { state.Set.Sidetone = hidpp.Call(hidpp.FeatureIndex(0x8300), 0)[0]; state.HasSidetone = true; }
        catch (NotSupportedException) { }
        catch (HidppError) { }
        try
        {
            var reply = hidpp.Call(hidpp.FeatureIndex(0x1F20), 0);
            state.Millivolts = reply[0] << 8 | reply[1];
            state.Charging = reply[2] == 3;
        }
        catch (NotSupportedException) { }
        catch (HidppError) { }
        try { ReadEqualizer(hidpp, state); }
        catch (NotSupportedException) { }
        catch (HidppError) { }
        if (!autoOff) return state;
        try { state.Set.AutoOffMinutes = hidpp.Call(hidpp.FeatureIndex(0x1F20), 1)[0]; state.HasOff = true; }
        catch (NotSupportedException) { }
        catch (HidppError) { }
        return state;
    }

    // 0x8310, from Logitech's spec (x8310) and the PRO X's report: fn 0 gives the band count and the dB range, fn 1 the frequencies
    // from a band (7 per call, big endian), fn 2 one signed byte per band (location 0, the stored equalizer). The PRO X stored bands
    // written with persistence 2 without applying them (CLAUDE.md); this writes persistence 1, RAM and EEPROM, and 0 while a band is
    // dragged, or 2 on a headset that refuses those (SetEqualizer). Experimental.
    static void ReadEqualizer(Hidpp hidpp, State state)
    {
        byte feature = hidpp.FeatureIndex(0x8310);
        var info = hidpp.Call(feature, 0);
        // fn 3 writes a persistence byte before the bands, in a 16-byte report.
        int count = Math.Min((int)info[0], 15);
        if (count == 0) return;
        var frequencies = new int[count];
        for (int start = 0; start < count; start += 7)
        {
            var reply = hidpp.Call(feature, 1, (byte)start);
            for (int i = 0; i < 7 && start + i < count; i++) frequencies[start + i] = reply[1 + 2 * i] << 8 | reply[2 + 2 * i];
        }
        var bands = hidpp.Call(feature, 2, 0);
        state.Range = Math.Max(1, (int)info[1]);
        state.Set.Bands = Enumerable.Range(0, count).Select(i => Math.Max(-state.Range, Math.Min(state.Range, (int)(sbyte)bands[i]))).ToArray();
        state.Frequencies = frequencies;
    }

    // keep: persistence 1, RAM and EEPROM; otherwise 0, RAM only (while a band is dragged, sparing the EEPROM). A headset that takes
    // only 2, EEPROM, like the G733 (oma-logitech, checked on one; g733-control and Solaar write 2), gets 2 once a band is let go and
    // nothing while it's dragged.
    public static void SetEqualizer(Hidpp hidpp, State state, int[] bands, bool keep)
    {
        // Error 02 is also any invalid argument: StoredOnly only once 2 worked, so a headset that plays 1 isn't left on 2.
        if (keep ? !state.StoredOnly : !state.StoredOnly && !state.RefusedDrag)
        {
            try { WriteBands(hidpp, keep ? 1 : 0, bands); return; }
            catch (HidppError ex)
            {
                if (ex.Code != 2) throw;
                if (!keep) { state.RefusedDrag = true; return; }
            }
        }
        if (!keep) return;
        WriteBands(hidpp, 2, bands);
        state.StoredOnly = true;
    }

    static void WriteBands(Hidpp hidpp, int persistence, int[] bands)
    {
        hidpp.Call(hidpp.FeatureIndex(0x8310), 3, new[] { (byte)persistence }.Concat(bands.Select(band => (byte)(sbyte)band)).ToArray());
    }

    public static void SetSidetone(Hidpp hidpp, int level)
    {
        hidpp.Call(hidpp.FeatureIndex(0x8300), 1, (byte)Math.Max(0, Math.Min(100, level)));
    }

    public static void SetOff(Hidpp hidpp, int minutes)
    {
        hidpp.Call(hidpp.FeatureIndex(0x1F20), 2, (byte)Math.Max(0, Math.Min(90, minutes)));
    }
}
