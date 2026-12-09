using System;
using System.Linq;
using System.Text;

// What the A50 X's base station holds (docs/research/a50x.md); -1 for what it didn't answer. Volume and the game/voice mix are the
// headset's wheel and buttons, so presets keep only the rest.
class A50XSettings
{
    public int Volume = -1, Mix = -1, Sidetone = -1, NoiseGate = -1, Light = -1, SleepMinutes = -1, Tones = -1;

    public A50XSettings Clone() { return (A50XSettings)MemberwiseClone(); }

    public string ToText() { return string.Join(",", Sidetone, NoiseGate, Light, SleepMinutes, Tones); }

    // Null when it isn't an A50 X preset.
    public static A50XSettings FromText(string text)
    {
        var parts = (text ?? "").Split(',');
        int[] values = new int[parts.Length];
        if (parts.Length != 5 || Enumerable.Range(0, 5).Any(i => !int.TryParse(parts[i], out values[i]))) return null;
        return new A50XSettings { Sidetone = values[0], NoiseGate = values[1], Light = values[2], SleepMinutes = values[3], Tones = values[4] };
    }
}

class A50XState
{
    public A50XSettings Set = new A50XSettings();
    public int MostSidetone = 6;
    // The noise gates the base station offers (0x0801 fn 3), null without one.
    public int[] Gates;
}

static class A50XProtocol
{
    public const int Battery = 0x0104, Sleep = 0x0108, Light = 0x0110, Volume = 0x0200, Sidetone = 0x0604, Mix = 0x0609, Tones = 0x060B,
        NoiseGate = 0x0801;
    public const int MostVolume = 21, MostMix = 12;
    public static readonly int[] SleepMinutes = { 0, 15, 30, 60 };

    // G HUB's names (MixerMic.NoiseGateSetting, from LibreHub).
    public static string GateName(int gate)
    {
        switch (gate)
        {
            case 0: return "Off";
            case 1: return "Home";
            case 2: return "Night";
            case 3: return "Stream";
            case 4: return "Tournament";
            case 5: return "Push to talk";
            case 6: return "ClearVoice";
        }
        return "Gate " + gate;
    }

    public static readonly string[] ToneNames = { "None", "All", "Minimal" };

    // Reads go unlogged: the log's list of reads is by HID++ feature id. A feature the base station lacks or won't read stays -1.
    static byte[] Read(Hidpp hidpp, int feature, int fn, params byte[] parameters)
    {
        try { return hidpp.CallUnlogged(hidpp.FeatureIndex(feature), fn, parameters); }
        catch (NotSupportedException) { return null; }
        catch (HidppError) { return null; }
    }

    public static A50XState Read(Hidpp hidpp)
    {
        var state = new A50XState();
        var set = state.Set;
        var reply = Read(hidpp, Volume, 0);
        if (reply != null) set.Volume = Math.Min(MostVolume, (int)reply[2]);
        reply = Read(hidpp, Sidetone, 0);
        if (reply != null)
        {
            var info = Read(hidpp, Sidetone, 2);
            if (info != null && info[2] > 1) state.MostSidetone = info[2] - 1;
            set.Sidetone = Math.Min(state.MostSidetone, (int)reply[3]);
        }
        // 0 all voice, 6 even, 12 all game (AstroBar, a50x-balance-lock); LibreHub's fn 2 `12` would be 18 as hex, so it isn't used.
        reply = Read(hidpp, Mix, 0);
        if (reply != null) set.Mix = Math.Min(MostMix, (int)reply[0]);
        reply = Read(hidpp, Sleep, 0);
        if (reply != null) set.SleepMinutes = reply[1];
        reply = Read(hidpp, Light, 0);
        if (reply != null) set.Light = Math.Min(100, (int)reply[0]);
        reply = Read(hidpp, Tones, 0);
        if (reply != null && reply[0] < ToneNames.Length) set.Tones = reply[0];
        reply = Read(hidpp, NoiseGate, 1);
        var gates = Read(hidpp, NoiseGate, 3);
        if (reply != null && gates != null && gates[0] > 0)
        {
            state.Gates = gates.Skip(1).Take(Math.Min((int)gates[0], 8)).Select(gate => (int)gate).ToArray();
            set.NoiseGate = reply[0];
        }
        return state;
    }

    // Each write as G HUB sends it (LibreHub): volume only on the render channel FF, sidetone `01 FF <step>`, sleep both bytes.
    public static void SetVolume(Hidpp hidpp, int level) { hidpp.Call(hidpp.FeatureIndex(Volume), 1, 0xFF, (byte)level); }

    public static void SetSidetone(Hidpp hidpp, int step) { hidpp.Call(hidpp.FeatureIndex(Sidetone), 1, 0x01, 0xFF, (byte)step); }

    public static void SetMix(Hidpp hidpp, int mix) { hidpp.Call(hidpp.FeatureIndex(Mix), 1, (byte)mix); }

    // A single byte stores never (LibreHub).
    public static void SetSleep(Hidpp hidpp, int minutes) { hidpp.Call(hidpp.FeatureIndex(Sleep), 1, 0x3C, (byte)minutes); }

    public static void SetLight(Hidpp hidpp, int percent) { hidpp.Call(hidpp.FeatureIndex(Light), 1, (byte)percent); }

    public static void SetTones(Hidpp hidpp, int tones) { hidpp.Call(hidpp.FeatureIndex(Tones), 1, (byte)tones); }

    public static void SetNoiseGate(Hidpp hidpp, int gate) { hidpp.Call(hidpp.FeatureIndex(NoiseGate), 2, (byte)gate); }

    // The base station's features (FeatureSet, 0x0001 fn 1 from each start, 14 a reply) and what the known getters answer, for a
    // report. Not the serial (0x0100 fn 2) or the name given to the headset (0x0101 fn 0).
    static readonly int[][] Getters =
    {
        new[] { 0x0100, 0, 1 }, new[] { 0x0101, 2 }, new[] { Battery, 0 }, new[] { Sleep, 0 }, new[] { Light, 0 },
        new[] { Volume, 0, 3 }, new[] { Sidetone, 0, 2 }, new[] { Mix, 0, 2 }, new[] { Tones, 0 }, new[] { NoiseGate, 0, 1, 3 },
        new[] { 0x0305, 0 }, new[] { 0x0004, 0 }
    };

    public static string Report(Hidpp hidpp)
    {
        var text = new StringBuilder();
        text.AppendLine();
        text.AppendLine("Centurion features");
        byte featureSet = hidpp.FeatureIndex(0x0001);
        int count = hidpp.CallUnlogged(featureSet, 0)[0];
        for (int start = 0; start <= count; start += 14)
        {
            var reply = hidpp.CallUnlogged(featureSet, 1, (byte)start);
            for (int i = 0; i < Math.Min(14, (int)reply[0]); i++)
                text.AppendLine(string.Format("{0:X2} {1:X2}{2:X2} type {3:X2} v{4}", start + i, reply[1 + 4 * i], reply[2 + 4 * i],
                    reply[3 + 4 * i], reply[4 + 4 * i]));
        }
        foreach (var getter in Getters)
            for (int i = 1; i < getter.Length; i++)
            {
                var reply = Read(hidpp, getter[0], getter[i]);
                text.AppendLine(string.Format("{0:X4} fn{1}={2}", getter[0], getter[i],
                    reply == null ? "none" : BitConverter.ToString(reply, 0, 16).Replace("-", " ")));
            }
        // Each equalizer instance's description, active slot and that slot's bands (0x020D, read only).
        for (int instance = 0; instance < 2; instance++)
        {
            var active = Read(hidpp, 0x020D, 3, (byte)instance);
            text.AppendLine(string.Format("020D instance {0} active={1}", instance,
                active == null ? "none" : BitConverter.ToString(active, 0, 16).Replace("-", " ")));
            if (active == null) continue;
            var bands = Read(hidpp, 0x020D, 1, (byte)instance, active[0]);
            text.AppendLine(string.Format("020D instance {0} slot {1}={2}", instance, active[0],
                bands == null ? "none" : BitConverter.ToString(bands, 0, 51).Replace("-", " ")));
        }
        var info = Read(hidpp, 0x020D, 0);
        text.AppendLine("020D fn0=" + (info == null ? "none" : BitConverter.ToString(info, 0, 37).Replace("-", " ")));
        return text.ToString();
    }

    // Writes what differs from sent (null: everything known).
    public static void Write(Hidpp hidpp, A50XSettings want, A50XSettings sent)
    {
        Func<Func<A50XSettings, int>, bool> changed = field => field(want) >= 0 && (sent == null || field(want) != field(sent));
        if (changed(settings => settings.Volume)) SetVolume(hidpp, want.Volume);
        if (changed(settings => settings.Mix)) SetMix(hidpp, want.Mix);
        if (changed(settings => settings.Sidetone)) SetSidetone(hidpp, want.Sidetone);
        if (changed(settings => settings.NoiseGate)) SetNoiseGate(hidpp, want.NoiseGate);
        if (changed(settings => settings.Light)) SetLight(hidpp, want.Light);
        if (changed(settings => settings.SleepMinutes)) SetSleep(hidpp, want.SleepMinutes);
        if (changed(settings => settings.Tones)) SetTones(hidpp, want.Tones);
    }
}
