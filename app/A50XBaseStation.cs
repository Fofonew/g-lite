using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

// The A50 X's base station: Centurion over its vendor collection's report 02 (docs/research/a50x.md), HID++ 2.0 in shape with its
// own framing, `02 0C <length> 00 <feature index> <fn << 4 | swid> <parameters>` in 64 bytes, the length counting from the 00. An error
// is `02 0C 05 00 FF <feature index> <fn/swid> <code>`. Calls, the log and feature lookup are Hidpp's.
class A50XBaseStation : Hidpp
{
    public const int ReportLength = 64;
    FileStream stream;
    readonly byte[] buffer = new byte[ReportLength];
    Task<int> pending;
    int calls = new Random().Next(15);

    protected A50XBaseStation() : base(false) { }

    public A50XBaseStation(string path) : base(false)
    {
        var handle = Devices.Open(path);
        if (handle.IsInvalid) throw new IOException("Can't open the base station (error " + System.Runtime.InteropServices.Marshal.GetLastWin32Error() + ")");
        stream = new FileStream(handle, FileAccess.ReadWrite, 1, true);
    }

    public override void Dispose() { if (stream != null) stream.Dispose(); }

    public static byte[] Frame(byte featureIndex, byte functionAndSoftware, byte[] parameters)
    {
        var frame = new byte[ReportLength];
        frame[0] = 0x02; frame[1] = 0x0C; frame[2] = (byte)(3 + parameters.Length);
        frame[4] = featureIndex; frame[5] = functionAndSoftware;
        Array.Copy(parameters, 0, frame, 6, parameters.Length);
        return frame;
    }

    // Software ids 1 to 15: 0 marks the base station's own events.
    byte Tag(int fn) { return (byte)(fn << 4 | 1 + (System.Threading.Interlocked.Increment(ref calls) & 0x7FFFFFFF) % 15); }

    protected override void Write(byte featureIndex, int fn, byte[] parameters) { WriteFrame(Frame(featureIndex, Tag(fn), parameters)); }

    protected override byte[] Send(byte featureIndex, int fn, byte[] parameters)
    {
        byte tag = Tag(fn);
        WriteFrame(Frame(featureIndex, tag, parameters));
        var deadline = DateTime.UtcNow.AddSeconds(3);
        while (true)
        {
            var reply = ReadFrame(deadline);
            if (reply == null) throw new TimeoutException("The base station didn't answer. Is it plugged in?");
            if (reply.Length < 8 || reply[0] != 0x02 || reply[1] != 0x0C || reply[3] != 0x00) continue;
            if (reply[4] == 0xFF && reply[5] == featureIndex && reply[6] == tag)
            {
                // Root answers error 05 for a feature the device lacks, where HID++ answers index 0.
                if (featureIndex == 0 && fn == 0 && reply[7] == 0x05) return new byte[ReportLength - 6];
                throw new HidppError(reply[7], string.Format("Centurion error 0x{0:x2} (feature {1}, fn {2})", reply[7], featureIndex, fn));
            }
            // The declared length isn't always right (AstroBar), so the whole report is returned.
            if (reply[4] == featureIndex && reply[5] == tag) return reply.Skip(6).ToArray();
        }
    }

    protected virtual void WriteFrame(byte[] frame) { stream.Write(frame, 0, frame.Length); }

    protected virtual byte[] ReadFrame(DateTime deadline)
    {
        if (pending == null) pending = stream.ReadAsync(buffer, 0, buffer.Length);
        var milliseconds = (int)(deadline - DateTime.UtcNow).TotalMilliseconds;
        if (milliseconds <= 0 || !pending.Wait(milliseconds)) return null;
        pending = null;
        return (byte[])buffer.Clone();
    }
}
