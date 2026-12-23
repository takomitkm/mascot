using Mascot.Core;

namespace Mascot.App;

/// <summary>
/// Settings dialog: hotkey toggle, animation frame rates, pack selection, click-through,
/// and per-event (click / drag) text + external voice file overrides.
/// Larger fixed-size dialog; when the screen is too small, scrolls vertically only.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly CheckBox _hotkeyCheck;
    private readonly CheckBox _clickThroughCheck;
    private readonly ComboBox _packCombo;
    private readonly TextBox _clickText;
    private readonly TextBox _clickVoice;
    private readonly TextBox _dragText;
    private readonly TextBox _dragVoice;
    private readonly Dictionary<AnimationKind, NumericUpDown> _fpsInputs = new();
    private readonly IReadOnlyList<MascotAnimation>? _animations;

    public SettingsForm(
        AppConfig config,
        IReadOnlyList<string> availablePacks,
        string? currentPack,
        IReadOnlyList<MascotAnimation>? animations)
    {
        _animations = animations;
        Text = "Mascot Settings";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        // Preferred large size; clamped to the working area so it always fits on small screens.
        var workArea = Screen.PrimaryScreen?.WorkingArea ?? new Rectangle(0, 0, 520, 560);
        int width = Math.Min(520, workArea.Width - 20);
        int height = Math.Min(560, workArea.Height - 20);
        ClientSize = new Size(Math.Max(340, width), Math.Max(240, height));

        var outer = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        outer.Scroll += (_, e) =>
        {
            // Vertical scrolling only: never allow horizontal scroll.
            if (e.ScrollOrientation == ScrollOrientation.HorizontalScroll && outer.HorizontalScroll.Value != 0)
            {
                outer.HorizontalScroll.Value = 0;
            }
        };
        Controls.Add(outer);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Width = ClientSize.Width - 24,
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        outer.Controls.Add(layout);

        int row = 0;

        // Resource pack selection
        layout.Controls.Add(new Label { Text = "Resource pack:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        var packRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        _packCombo = new ComboBox
        {
            Width = 260,
            DropDownStyle = ComboBoxStyle.DropDownList,
        };
        foreach (string path in availablePacks)
        {
            _packCombo.Items.Add(path);
        }

        if (currentPack is not null && !_packCombo.Items.Contains(currentPack))
        {
            _packCombo.Items.Add(currentPack);
        }

        if (currentPack is not null)
        {
            _packCombo.SelectedItem = currentPack;
        }
        else if (_packCombo.Items.Count > 0)
        {
            _packCombo.SelectedIndex = 0;
        }

        var browse = new Button { Text = "Browse…", Width = 85 };
        browse.Click += (_, _) => BrowsePack();
        packRow.Controls.Add(_packCombo);
        packRow.Controls.Add(browse);
        layout.Controls.Add(packRow, 1, row++);

        layout.Controls.Add(new Label { Text = "Interaction:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        var toggles = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true };
        _hotkeyCheck = new CheckBox { Text = "Enable Alt+F9 click-through hotkey", AutoSize = true, Checked = config.HotkeyEnabled };
        _clickThroughCheck = new CheckBox { Text = "Click-through (ignore mouse)", AutoSize = true, Checked = config.ClickThrough };
        toggles.Controls.Add(_hotkeyCheck);
        toggles.Controls.Add(_clickThroughCheck);
        layout.Controls.Add(toggles, 1, row++);

        // Per-event text + external voice file (KanMas3D-style click/drag settings).
        layout.Controls.Add(new Label { Text = "Click / drag:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        var eventPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true };
        eventPanel.Controls.Add(new Label { Text = "Click text:", AutoSize = true });
        _clickText = new TextBox { Width = 300, Text = config.ClickText ?? string.Empty, PlaceholderText = "Blank = pack phrase" };
        eventPanel.Controls.Add(_clickText);
        _clickVoice = AddVoiceRow(eventPanel, "Click voice:", config.ClickVoice);
        eventPanel.Controls.Add(new Label { Text = "Drag text:", AutoSize = true });
        _dragText = new TextBox { Width = 300, Text = config.DragText ?? string.Empty, PlaceholderText = "Blank = none" };
        eventPanel.Controls.Add(_dragText);
        _dragVoice = AddVoiceRow(eventPanel, "Drag voice:", config.DragVoice);
        layout.Controls.Add(eventPanel, 1, row++);

        // Animation FPS: numeric input only, no track bar / slider.
        layout.Controls.Add(new Label { Text = "Animation FPS:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        var fpsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoSize = true };
        foreach (AnimationKind kind in Enum.GetValues<AnimationKind>())
        {
            int defaultFps = animations is not null && (int)kind < animations.Count
                ? animations[(int)kind].FrameRate
                : 8;
            int fps = config.FrameRates.TryGetValue(kind.ToString(), out int configured) ? configured : defaultFps;
            var fpsRow = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
            fpsRow.Controls.Add(new Label { Text = kind.ToString(), Width = 90 });
            var input = new NumericUpDown
            {
                Minimum = 1,
                Maximum = 60,
                Value = Math.Clamp(fps, 1, 60),
                Width = 70,
            };
            fpsRow.Controls.Add(input);
            fpsRow.Controls.Add(new Label { Text = "fps (1–60)", AutoSize = true, Padding = new Padding(8, 3, 0, 0) });
            _fpsInputs[kind] = input;
            fpsPanel.Controls.Add(fpsRow);
        }

        layout.Controls.Add(fpsPanel, 1, row++);

        // Buttons: Restore Defaults, Cancel, OK
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, AutoSize = true };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 85 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 85 };
        var restore = new Button { Text = "Restore Defaults", Name = "RestoreDefaults", Width = 130 };
        restore.Click += (_, _) => RestoreDefaults();
        ok.Click += (_, _) => Apply();
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(restore);
        layout.Controls.Add(new Label(), 0, row);
        layout.Controls.Add(buttons, 1, row);
    }

    public event Action<string>? PackSelected;

    public event Action<bool>? HotkeyChanged;

    public event Action<bool>? ClickThroughChanged;

    public event Action<AnimationKind, int>? FrameRateChanged;

    public AppConfig ResultConfig { get; } = new();

    internal bool HotkeyEnabled => _hotkeyCheck.Checked;

    internal bool ClickThroughEnabled => _clickThroughCheck.Checked;

    internal string ClickTextValue => _clickText.Text.Trim();

    internal string ClickVoiceValue => _clickVoice.Text.Trim();

    internal string DragTextValue => _dragText.Text.Trim();

    internal string DragVoiceValue => _dragVoice.Text.Trim();

    internal int GetFrameRate(AnimationKind kind) => (int)_fpsInputs[kind].Value;

    internal bool ContainsRestoreDefaultsButton() =>
        Controls.Find("RestoreDefaults", true).Length > 0;

    internal bool ContainsTrackBar() => HasControl(this, static c => c is TrackBar);

    internal bool VerticalScrollOnly() => HasControl(this, static c => c is Panel p && p.AutoScroll);

    private static string? NullIfBlank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool HasControl(Control parent, Func<Control, bool> predicate)
    {
        foreach (Control child in parent.Controls)
        {
            if (predicate(child) || HasControl(child, predicate))
            {
                return true;
            }
        }

        return false;
    }

    private string? SelectedPack => _packCombo.SelectedItem as string;

    private static TextBox AddVoiceRow(FlowLayoutPanel parent, string label, string? initialValue)
    {
        var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
        row.Controls.Add(new Label { Text = label, Width = 90 });
        var text = new TextBox { Width = 210, Text = initialValue ?? string.Empty, PlaceholderText = "*.wav / *.mp3" };
        row.Controls.Add(text);
        var browse = new Button { Text = "…", Width = 30, Height = 23 };
        browse.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Choose a voice file",
                Filter = "Voice files (*.wav;*.mp3)|*.wav;*.mp3|All files (*.*)|*.*",
                CheckFileExists = true,
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                text.Text = dialog.FileName;
            }
        };
        row.Controls.Add(browse);
        parent.Controls.Add(row);
        return text;
    }

    private void BrowsePack()
    {
        using var dialog = new FolderBrowserDialog { Description = "Choose a resource pack folder" };
        if (dialog.ShowDialog() == DialogResult.OK && PackPathResolver.IsValidPack(dialog.SelectedPath))
        {
            if (!_packCombo.Items.Contains(dialog.SelectedPath))
            {
                _packCombo.Items.Add(dialog.SelectedPath);
            }

            _packCombo.SelectedItem = dialog.SelectedPath;
        }
    }

    /// <summary>Reset all controls to defaults (hotkey off, click-through off, pack FPS).</summary>
    public void RestoreDefaults()
    {
        _hotkeyCheck.Checked = false;
        _clickThroughCheck.Checked = false;
        _clickText.Clear();
        _clickVoice.Clear();
        _dragText.Clear();
        _dragVoice.Clear();
        if (_packCombo.Items.Count > 0)
        {
            _packCombo.SelectedIndex = 0;
        }

        foreach (var (kind, input) in _fpsInputs)
        {
            int defaultFps = _animations is not null && (int)kind < _animations.Count
                ? _animations[(int)kind].FrameRate
                : 8;
            input.Value = Math.Clamp(defaultFps, 1, 60);
        }
    }

    private void Apply()
    {
        ResultConfig.PackPath = SelectedPack;
        ResultConfig.HotkeyEnabled = _hotkeyCheck.Checked;
        ResultConfig.ClickThrough = _clickThroughCheck.Checked;
        ResultConfig.ClickText = NullIfBlank(_clickText.Text);
        ResultConfig.ClickVoice = NullIfBlank(_clickVoice.Text);
        ResultConfig.DragText = NullIfBlank(_dragText.Text);
        ResultConfig.DragVoice = NullIfBlank(_dragVoice.Text);
        foreach (var (kind, input) in _fpsInputs)
        {
            ResultConfig.FrameRates[kind.ToString()] = (int)input.Value;
        }

        if (SelectedPack is not null)
        {
            PackSelected?.Invoke(SelectedPack);
        }

        HotkeyChanged?.Invoke(ResultConfig.HotkeyEnabled);
        ClickThroughChanged?.Invoke(ResultConfig.ClickThrough);
        foreach (var (kind, input) in _fpsInputs)
        {
            FrameRateChanged?.Invoke(kind, (int)input.Value);
        }
    }
}
