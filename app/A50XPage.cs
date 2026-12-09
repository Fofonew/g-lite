using System;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

// The A50 X, through its base station (A50XProtocol over A50XBaseStation): every change is sent at once, and the base station keeps it.
// Its events (Heard) keep the screen as the headset's wheel and buttons set it.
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
    // By equalizer instance (A50XProtocol.Microphone, Headphones): its section, preset and bands. A band's slider is in half dB.
    readonly RoundedBox[] equalizers = new RoundedBox[2];
    readonly Dropdown[] equalizerPresets = new Dropdown[2];
    readonly RowText[][] bandTexts = new RowText[2][];
    readonly Slider[][] bandSliders = new Slider[2][];
    readonly Label[][] bandValues = new Label[2][];
    static readonly string[] EqualizerNames = { "Microphone", "Headphones" };
    const int PictureHeight = 168, HalfDecibel = 10, MostHalfDecibels = 12;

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

        AddEqualizer(A50XProtocol.Headphones, "Equalizer");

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

        AddEqualizer(A50XProtocol.Microphone, "Microphone equalizer");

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

    void AddEqualizer(int instance, string title)
    {
        Label heading;
        var box = equalizers[instance] = rows.Section(title, out heading);
        string name = EqualizerNames[instance];
        int presetRow = rows.Row(box);
        Rows.Row(box, presetRow, "Preset", "");
        var presets = equalizerPresets[instance] = Rows.Dropdown(box, presetRow, name + " preset");
        presets.Picked += index =>
        {
            var equalizer = state == null ? null : state.Equalizers[instance];
            if (equalizer == null || index < 0 || index >= equalizer.Presets.Count) return;
            current.Bands[instance] = (int[])equalizer.Presets[index].Clone();
            Changed(true);
        };
        bandTexts[instance] = new RowText[A50XProtocol.BandCount];
        bandSliders[instance] = new Slider[A50XProtocol.BandCount];
        bandValues[instance] = new Label[A50XProtocol.BandCount];
        for (int i = 0; i < A50XProtocol.BandCount; i++)
        {
            int band = i;
            int row = rows.Row(box);
            bandTexts[instance][i] = Rows.Row(box, row, "", "");
            var slider = bandSliders[instance][i] = Rows.Slider(box, row, name + " band " + (i + 1), out bandValues[instance][i]);
            slider.Max = 2 * MostHalfDecibels;
            slider.Step = 1;
            // A drag is sent once let go: each write goes into the base station's memory. The keys and the wheel send at once.
            slider.Changed += (s, e) =>
            {
                if (loading || state == null || current.Bands[instance] == null) return;
                current.Bands[instance][band] = A50XProtocol.FlatGain + (slider.Value - MostHalfDecibels) * HalfDecibel;
                if (slider.Dragging) Moved(); else Changed(false);
            };
            slider.Released += (s, e) => { if (state != null) { debounce.Stop(); Send(); } };
        }
    }

    bool Holding(int instance) { return bandSliders[instance].Any(slider => slider.Dragging); }

    static string GainText(int gain)
    {
        double decibels = (gain - A50XProtocol.FlatGain) / 20.0;
        return (decibels > 0 ? "+" : "") + decibels.ToString("0.##", CultureInfo.InvariantCulture) + " dB";
    }

    protected override bool SendsAgain { get { return true; } }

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
        for (int instance = 0; instance < 2; instance++)
            if (next.Bands[instance] != null && preset.Bands[instance] != null) next.Bands[instance] = (int[])preset.Bands[instance].Clone();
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
        // The equalizers show only once read.
        for (int instance = 0; instance < 2; instance++)
            rows.ShowSection(equalizers[instance], ready && state.Equalizers[instance] != null && current.Bands[instance] != null);
        FitBody(rows.Place(Scaled, true));
        for (int instance = 0; instance < 2; instance++) RefreshEqualizer(instance);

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

    void RefreshEqualizer(int instance)
    {
        var equalizer = state == null ? null : state.Equalizers[instance];
        var gains = current.Bands[instance];
        if (equalizer == null || gains == null) return;
        int picked = equalizer.Presets.FindIndex(preset => preset.SequenceEqual(gains));
        var presets = equalizerPresets[instance];
        presets.Items.Clear();
        presets.Items.AddRange(A50XProtocol.PresetNames[instance].Take(equalizer.Presets.Count).ToArray());
        if (picked < 0) presets.Items.Add("Custom");
        presets.Index = picked < 0 ? presets.Items.Count - 1 : picked;
        presets.Invalidate();
        for (int i = 0; i < A50XProtocol.BandCount; i++)
        {
            var slider = bandSliders[instance][i];
            var frequency = HeadsetPage.FrequencyText(equalizer.Frequencies[i]);
            bandTexts[instance][i].Title.Text = frequency;
            slider.AccessibleName = EqualizerNames[instance] + " " + frequency;
            int halfDecibels = (int)Math.Round((gains[i] - A50XProtocol.FlatGain) / (double)HalfDecibel);
            if (!slider.Dragging) slider.Value = Math.Max(0, Math.Min(2 * MostHalfDecibels, halfDecibels + MostHalfDecibels));
            bandValues[instance][i].Text = GainText(gains[i]);
            slider.Invalidate();
        }
    }

    // A band dragged: shown, sent once let go. The sequence stays, so a send already queued still goes.
    void Moved()
    {
        dirty = true;
        Edited();
        RefreshControls();
        ClearStatus();
    }

    // What the base station says changed: the wheel, the mix buttons, G HUB, or G-Lite's own writes. While a change is still being
    // sent, its events may be older than what's shown, so they're dropped: the next event shows the change, or the next load. Returns
    // the battery an event gives, or -1.
    public int Heard(byte[] report)
    {
        int feature;
        if (state == null || sent == null || report.Length < 10 || report[5] != 0x00 || !state.Features.TryGetValue(report[4], out feature))
            return -1;
        if (feature == A50XProtocol.Battery) return report[6] <= 100 ? report[6] : -1;
        if (feature == A50XProtocol.Dock)
        {
            if (report[6] == 0x00) SendSidetoneAgain();
            return -1;
        }
        if (debounce.Enabled || !Queue.IsCompleted || volume.Dragging || mix.Dragging || sidetone.Dragging || light.Dragging
            || Holding(0) || Holding(1)) return -1;
        if (A50XProtocol.Heard(state, report, current, sent) == 0) return -1;
        // The wheel and the buttons aren't G-Lite's changes: Revert keeps them.
        if (feature == A50XProtocol.Volume || feature == A50XProtocol.Mix) A50XProtocol.Heard(state, report, stored);
        RefreshControls();
        return -1;
    }

    // The headset came off the dock or was turned on: one that was docked when the base station started comes up without sidetone,
    // and the step written again brings it back (LibreHub).
    void SendSidetoneAgain()
    {
        if (current.Sidetone < 0) return;
        int step = current.Sidetone;
        RunOnDevice(hidpp => A50XProtocol.SetSidetone(hidpp, step), null, message => { });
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
        var deviceState = state;
        // A band still held is sent once let go.
        for (int instance = 0; instance < 2; instance++)
            if (Holding(instance) && sent != null) want.Bands[instance] = sent.Bands[instance] == null ? null : (int[])sent.Bands[instance].Clone();
        int startedAt = ++sequence;
        RunOnDevice(hidpp =>
        {
            if (startedAt != sequence) return;
            A50XProtocol.Write(hidpp, deviceState, want, sent);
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
