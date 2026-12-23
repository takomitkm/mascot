using Mascot.Core;

namespace Mascot.App;

/// <summary>
/// Settings dialog: hotkey toggle, animation frame rates, pack selection, click-through.
/// </summary>
public sealed class SettingsForm : Form
{
    private readonly CheckBox _hotkeyCheck;
    private readonly CheckBox _clickThroughCheck;
    private readonly ComboBox _packCombo;
    private readonly Dictionary<AnimationKind, NumericUpDown> _fpsInputs = new();

    public SettingsForm(
        AppConfig config,
        IReadOnlyList<string> availablePacks,
        string? currentPack,
        IReadOnlyList<MascotAnimation>? animations)
    {
        Text = "Mascot Settings";
        Width = 420;
        Height = 420;
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 4,
            Padding = new Padding(12),
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        Controls.Add(layout);

        // Row 0: pack selection
        layout.Controls.Add(new Label { Text = "Resource pack:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 0);
        var packRow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        _packCombo = new ComboBox
        {
            Width = 180,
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

        var browse = new Button { Text = "Browse…", Width = 75 };
        browse.Click += (_, _) => BrowsePack();
        packRow.Controls.Add(_packCombo);
        packRow.Controls.Add(browse);
        layout.Controls.Add(packRow, 1, 0);

        // Row 1: hotkey + click-through
        var toggles = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown };
        _hotkeyCheck = new CheckBox { Text = "Enable Alt+F9 click-through hotkey", AutoSize = true, Checked = config.HotkeyEnabled };
        _clickThroughCheck = new CheckBox { Text = "Click-through (ignore mouse)", AutoSize = true, Checked = config.ClickThrough };
        toggles.Controls.Add(_hotkeyCheck);
        toggles.Controls.Add(_clickThroughCheck);
        layout.Controls.Add(new Label { Text = "Interaction:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 1);
        layout.Controls.Add(toggles, 1, 1);

        // Row 2: animation fps
        layout.Controls.Add(new Label { Text = "Animation FPS:", AutoSize = true, Anchor = AnchorStyles.Left }, 0, 2);
        var fpsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, AutoScroll = true };
        foreach (AnimationKind kind in Enum.GetValues<AnimationKind>())
        {
            int defaultFps = animations is not null && (int)kind < animations.Count
                ? animations[(int)kind].FrameRate
                : 8;
            int fps = config.FrameRates.TryGetValue(kind.ToString(), out int configured) ? configured : defaultFps;
            var row = new FlowLayoutPanel { FlowDirection = FlowDirection.LeftToRight, AutoSize = true };
            row.Controls.Add(new Label { Text = kind.ToString().PadRight(8), Width = 70 });
            var input = new NumericUpDown { Minimum = 1, Maximum = 60, Value = Math.Clamp(fps, 1, 60), Width = 60 };
            row.Controls.Add(input);
            _fpsInputs[kind] = input;
            fpsPanel.Controls.Add(row);
        }

        layout.Controls.Add(fpsPanel, 1, 2);

        // Row 3: buttons
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Width = 75 };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 75 };
        ok.Click += (_, _) => Apply();
        buttons.Controls.Add(ok);
        buttons.Controls.Add(cancel);
        layout.Controls.Add(new Label(), 0, 3);
        layout.Controls.Add(buttons, 1, 3);
    }

    public event Action<string>? PackSelected;

    public event Action<bool>? HotkeyChanged;

    public event Action<bool>? ClickThroughChanged;

    public event Action<AnimationKind, int>? FrameRateChanged;

    public AppConfig ResultConfig { get; } = new();

    private string? SelectedPack => _packCombo.SelectedItem as string;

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

    private void Apply()
    {
        ResultConfig.PackPath = SelectedPack;
        ResultConfig.HotkeyEnabled = _hotkeyCheck.Checked;
        ResultConfig.ClickThrough = _clickThroughCheck.Checked;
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
