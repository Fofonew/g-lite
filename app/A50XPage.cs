using System;
using System.Linq;
using System.Windows.Forms;

// The A50 X, through its base station (A50XProtocol over A50XBaseStation): every change is sent at once, and the base station keeps it.
class A50XPage : DevicePage
{
    A50XSettings current = new A50XSettings(), stored, sent;
    A50XState state;
    bool loading, dirty;
    int sequence;
    int[] sleepMinutes = A50XProtocol.SleepMinutes;
    readonly Timer debounce = new Timer { Interval = 120 };

    internal override bool Busy { get { return debounce.Enabled; } }

    readonly HeadsetPicture picture;
    readonly RowLayout rows;
    readonly RoundedBox headset, microphone, baseStation, power;
    readonly int volumeRow, mixRow, sideRow, tonesRow, lightRow;
    readonly RowText volumeText, mixText, sideText, tonesText, gateText, lightText, sleepText;
    readonly Slider volume, mix, sidetone, light;
    readonly Label volumeValue, mixValue, sideValue, lightValue;
    readonly Dropdown tones, gate, sleep;
    const int PictureHeight = 168;

    public A50XPage(FoundDevice found, Hidpp fake)
        : base(found, fake, found.ShortName, "headset", "profile." + found.SettingsKey + ".")
    {
        debounce.Tick += (s, e) => { debounce.Stop(); Send(); };

        picture = Ui.Add(this, new HeadsetPicture(), 20, BodyTop, Rows.Width, PictureHeight);
        var sheet = UseBody(BodyTop + PictureHeight + PictureGap).Sheet;
        rows = new RowLayout(sheet);

        Label heading;
        headset = rows.Section("Headset", out heading);
        volumeRow = rows.Row(headset);
        volumeText = Rows.Row(headset, volumeRow, "Volume", "");
        volume = Rows.Slider(headset, volumeRow, "Volume", out volumeValue);
        volume.Max = A50XProtocol.MostVolume;
        volume.Step = 1;
        volume.Changed += (s, e) => { current.Volume = volume.Value; Changed(false); };
        mixRow = rows.Row(headset);
        mixText = Rows.Row(headset, mixRow, "Game and voice", "");
        mix = Rows.Slider(headset, mixRow, "Game and voice", out mixValue);
        mix.Max = A50XProtocol.MostMix;
        mix.Step = 1;
        mix.Changed += (s, e) => { current.Mix = mix.Value; Changed(false); };
        sideRow = rows.Row(headset);
        sideText = Rows.Row(headset, sideRow, "Sidetone", "");
        sidetone = Rows.Slider(headset, sideRow, "Sidetone", out sideValue);
        sidetone.Step = 1;
        sidetone.Changed += (s, e) => { current.Sidetone = sidetone.Value; Changed(false); };
        tonesRow = rows.Row(headset);
        tonesText = Rows.Row(headset, tonesRow, "Headset tones", "");
        tones = Rows.Dropdown(headset, tonesRow, "Headset tones");
        tones.Items.AddRange(A50XProtocol.ToneNames);
        tones.Picked += index => { current.Tones = index; Changed(true); };

        microphone = rows.Section("Microphone", out heading);
        int gateRow = rows.Row(microphone);
        gateText = Rows.Row(microphone, gateRow, "Noise gate", "");
        gate = Rows.Dropdown(microphone, gateRow, "Noise gate");
        gate.Picked += index =>
        {
            if (state == null || state.Gates == null || index < 0 || index >= state.Gates.Length) return;
            current.NoiseGate = state.Gates[index];
            Changed(true);
        };

        baseStation = rows.Section("Base station", out heading);
        lightRow = rows.Row(baseStation);
        lightText = Rows.Row(baseStation, lightRow, "Light", "");
        light = Rows.Slider(baseStation, lightRow, "Light", out lightValue);
        light.Changed += (s, e) => { current.Light = light.Value; Changed(false); };

        power = rows.Section("Power", out heading);
        int sleepRow = rows.Row(power);
        sleepText = Rows.Row(power, sleepRow, "Turn off after", "");
        sleep = Rows.Dropdown(power, sleepRow, "Turn off after");
        sleep.Picked += index => { current.SleepMinutes = sleepMinutes[index]; Changed(true); };

        RefreshControls();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) debounce.Dispose();
        base.Dispose(disposing);
    }

    public override void Restyle() { RefreshControls(); }

    protected override bool Unsaved { get { return dirty; } }

    protected override string Current() { return current.ToText(); }

    // A preset sets only what the base station answered for.
    protected override void ApplyPreset(string text)
    {
        var preset = A50XSettings.FromText(text);
        if (preset == null || state == null) return;
        var next = current.Clone();
        if (next.Sidetone >= 0 && preset.Sidetone >= 0) next.Sidetone = Math.Min(state.MostSidetone, preset.Sidetone);
        if (next.NoiseGate >= 0 && state.Gates.Contains(preset.NoiseGate)) next.NoiseGate = preset.NoiseGate;
        if (next.Light >= 0 && preset.Light >= 0) next.Light = Math.Min(100, preset.Light);
        if (next.SleepMinutes >= 0 && preset.SleepMinutes >= 0) next.SleepMinutes = Math.Min(255, preset.SleepMinutes);
        if (next.Tones >= 0 && preset.Tones >= 0 && preset.Tones < A50XProtocol.ToneNames.Length) next.Tones = preset.Tones;
        current = next;
        Changed(true);
    }

    protected override void Revert()
    {
        if (stored == null) return;
        current = stored.Clone();
        Changed(true);
        dirty = false;
        ClearStatus();
    }

    static string SleepText(int minutes) { return minutes == 0 ? "Never" : minutes + " min"; }

    static string MixText(int value)
    {
        int middle = A50XProtocol.MostMix / 2;
        return value == middle ? "Even" : value > middle ? "Game +" + (value - middle) : "Voice +" + (middle - value);
    }

    void RefreshControls()
    {
        loading = true;
        bool ready = state != null;
        bool hasVolume = ready && current.Volume >= 0, hasMix = ready && current.Mix >= 0, hasSide = ready && current.Sidetone >= 0,
            hasTones = ready && current.Tones >= 0, hasGate = ready && current.NoiseGate >= 0, hasLight = ready && current.Light >= 0,
            hasSleep = ready && current.SleepMinutes >= 0;
        // Before the base station is read every row shows; then only those it answered for.
        rows.ShowRow(headset, volumeRow, !ready || hasVolume);
        rows.ShowRow(headset, mixRow, !ready || hasMix);
        rows.ShowRow(headset, sideRow, !ready || hasSide);
        rows.ShowRow(headset, tonesRow, !ready || hasTones);
        rows.ShowSection(microphone, !ready || hasGate);
        rows.ShowSection(baseStation, !ready || hasLight);
        FitBody(rows.Place(Scaled, true));

        volumeText.Enable(hasVolume);
        volume.Enabled = hasVolume;
        if (hasVolume && !volume.Dragging) volume.Value = current.Volume;
        volumeValue.Text = hasVolume ? current.Volume + " of " + A50XProtocol.MostVolume : "";
        volume.Invalidate();
        mixText.Enable(hasMix);
        mix.Enabled = hasMix;
        if (hasMix && !mix.Dragging) mix.Value = current.Mix;
        mixValue.Text = hasMix ? MixText(current.Mix) : "";
        mix.Invalidate();
        sideText.Enable(hasSide);
        sidetone.Enabled = hasSide;
        sidetone.Max = ready ? state.MostSidetone : 6;
        if (hasSide && !sidetone.Dragging) sidetone.Value = current.Sidetone;
        sideValue.Text = !hasSide ? "" : current.Sidetone == 0 ? "Off" : current.Sidetone + " of " + state.MostSidetone;
        sidetone.Invalidate();
        tonesText.Enable(hasTones);
        tones.Enabled = hasTones;
        tones.Index = hasTones ? current.Tones : -1;
        tones.Invalidate();
        gateText.Enable(hasGate);
        gate.Items.Clear();
        if (hasGate) gate.Items.AddRange(state.Gates.Select(A50XProtocol.GateName).ToArray());
        gate.Enabled = hasGate;
        gate.Index = hasGate ? Array.IndexOf(state.Gates, current.NoiseGate) : -1;
        gate.Invalidate();
        lightText.Enable(hasLight);
        light.Enabled = hasLight;
        if (hasLight && !light.Dragging) light.Value = current.Light;
        lightValue.Text = hasLight ? current.Light + "%" : "";
        light.Invalidate();
        sleepMinutes = hasSleep && !A50XProtocol.SleepMinutes.Contains(current.SleepMinutes)
            ? A50XProtocol.SleepMinutes.Concat(new[] { current.SleepMinutes }).OrderBy(minutes => minutes).ToArray()
            : A50XProtocol.SleepMinutes;
        sleep.Items.Clear();
        sleep.Items.AddRange(sleepMinutes.Select(SleepText).ToArray());
        sleep.Index = hasSleep ? Array.IndexOf(sleepMinutes, current.SleepMinutes) : -1;
        sleep.Enabled = hasSleep;
        sleep.Invalidate();
        sleepText.Enable(hasSleep);
        loading = false;
    }

    void Changed(bool now)
    {
        if (loading || state == null) return;
        dirty = true;
        sequence++;
        Edited();
        RefreshControls();
        ClearStatus();
        // While a slider moves, sent at most every 120 ms.
        if (now) { debounce.Stop(); Send(); }
        else if (!debounce.Enabled) debounce.Start();
    }

    protected override void ClearStatus()
    {
        if (state != null && current.Volume < 0 && current.Sidetone < 0 && current.Light < 0)
        {
            ShowStatus("The base station didn't answer. Is it plugged in?", true, Load, "Try again");
            return;
        }
        ShowStatus(state == null ? "" : dirty ? "Applied to the headset" : "Matches the headset");
    }

    void Send()
    {
        var want = current.Clone();
        int startedAt = ++sequence;
        RunOnDevice(hidpp =>
        {
            if (startedAt != sequence) return;
            A50XProtocol.Write(hidpp, want, sent);
            sent = want;
        }, () => { if (startedAt == sequence) ClearStatus(); }, message =>
        {
            // What was refused shows as it was last sent.
            ShowError(message);
            if (sent != null && startedAt == sequence) { current = sent.Clone(); RefreshControls(); }
        });
    }

    public override void Load()
    {
        debounce.Stop();
        ShowStatus("Reading the base station…");
        A50XState read = null;
        int startedAt = sequence;
        RunOnDevice(hidpp => read = A50XProtocol.Read(hidpp), () =>
        {
            state = read;
            stored = read.Set.Clone();
            if (startedAt == sequence)
            {
                current = read.Set.Clone();
                sent = read.Set.Clone();
                dirty = false;
            }
            RefreshControls();
            Loaded();
        });
    }
}
