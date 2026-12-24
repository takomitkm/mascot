using Mascot.Core;
using Mascot.PackFormat;
using Mascot.Platform.Windows.Audio;
using Mascot.Platform.Windows.Display;

namespace Mascot.App;

/// <summary>Composition root: loads a pack, drives the timer, and keeps the native window alive.</summary>
public sealed class PetApplicationContext : ApplicationContext
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 125 };
    private readonly NotifyIcon _tray;
    private readonly ClipPlayer _audio = new();
    private readonly SpeechBubble _bubble = new();
    private readonly string _configPath;
    private AppConfig _config;
    private MascotPet _pet = new();
    private LayeredWindow? _window;
    private WindowInput? _input;
    private string? _packPath;
    private int _framesPresented;
    private long _bubbleHideAt;
    private int _scriptCursor;
    private string? _scriptId;
    private bool _startAnnounced;
    private bool _exiting;

    private const int BubbleDurationMs = 2500;

    /// <summary>Menu labels shared by the tray icon and the pet right-click menu.</summary>
    internal static readonly string[] MenuLabels = { "Settings…", "Exit" };

    public PetApplicationContext(string[] args)
    {
        string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        _configPath = Path.Combine(exeDir, "config.json");
        _config = AppConfig.Load(_configPath);

        // WinForms NotifyIcon handles TaskbarCreated (Explorer restart) re-registration
        // internally, uses its own hidden NativeWindow (decoupled from the pet window),
        // and degrades gracefully if the shell refuses registration. It does not require
        // EnableVisualStyles or a writable %TEMP%.
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Mascot",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(OpenSettings, () => Application.Exit()),
        };

        _timer.Tick += OnTimer;
        LoadFromArgs(args);
    }

    /// <summary>WinForms menu definition used by the Settings dialog tests.</summary>
    internal static ContextMenuStrip BuildTrayMenu(Action openSettings, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add(MenuLabels[0], null, (_, _) => openSettings());
        menu.Items.Add(MenuLabels[1], null, (_, _) => exit());
        return menu;
    }

    private void LoadFromArgs(string[] args)
    {
        string? pack = PackPathResolver.Resolve(args, _config);
        if (pack is null)
        {
            OpenSettings();
            return;
        }

        LoadPack(pack);
    }

    private void LoadPack(string path)
    {
        try
        {
            MascotPack pack = new DirectoryPackSource(path).Load();
            _packPath = path;
            _config.PackPath = path;
            _pet = new MascotPet();
            MascotRuntime.Init(_pet, pack);

            _input?.Dispose();
            _window?.Dispose();
            _bubble.Hide();
            _scriptId = null;
            _scriptCursor = 0;
            _window = new LayeredWindow(pack.FrameWidth, pack.FrameHeight, 200, 200);
            if (_config.ClickThrough)
            {
                _window.ToggleClickThrough();
            }

            _input = new WindowInput(_window, _config.HotkeyEnabled);
            _input.PackDropped += OnPackDropped;
            _input.SettingsRequested += OpenSettings;
            _input.Clicked += OnPetClicked;
            _input.DoubleClicked += OnPetDoubleClicked;
            _input.DragStarted += OnPetDragStarted;
            _input.ExitRequested += () => Application.Exit();

            _framesPresented = 0;
            _scriptCursor = 0;
            _scriptId = null;
            ApplyFrameRates();
            UpdateTimerInterval();
            _timer.Start();
            SaveConfig();

            MascotFrame? frame = MascotRuntime.CurrentFrame(_pet);
            if (frame is not null)
            {
                _window.Present(frame);
            }

            // Reflect the loaded pack in the tray tooltip. WinForms NotifyIcon
            // re-registers itself on Explorer restart (TaskbarCreated) internally,
            // so no explicit re-registration is needed here.
            _tray.Text = $"Mascot — {pack.Title}";

            // Announce a startup line once per process (KanMas3D StartCount/StartText/StartVoice).
            if (!_startAnnounced)
            {
                _startAnnounced = true;
                SpeakRandom(_config.StartLines, pack, fallbackText: null, fallbackClip: null);
            }
        }
        catch (Exception ex) when (ex is PackValidationException or IOException or UnauthorizedAccessException)
        {
            _timer.Stop();
            MessageBox.Show(ex.Message, "Mascot — pack error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void SaveConfig()
    {
        try
        {
            _config.Save(_configPath);
        }
        catch (IOException)
        {
            // Settings remain in memory if config.json cannot be written.
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private void OpenSettings()
    {
        string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        string packsDir = Path.Combine(exeDir, "packs");
        var packs = Directory.Exists(packsDir)
            ? Directory.EnumerateDirectories(packsDir)
                .Where(PackPathResolver.IsValidPack)
                .OrderBy(static p => p, StringComparer.OrdinalIgnoreCase)
                .ToList()
            : new List<string>();

        using var form = new SettingsForm(_config, packs, _packPath, _pet.Pack?.Animations);
        form.PackSelected += path =>
        {
            if (!string.Equals(path, _packPath, StringComparison.OrdinalIgnoreCase))
            {
                LoadPack(path);
            }
        };
        form.HotkeyChanged += enabled =>
        {
            _config.HotkeyEnabled = enabled;
            _input?.SetHotkeyEnabled(enabled);
        };
        form.ClickThroughChanged += enabled =>
        {
            if (_config.ClickThrough != enabled)
            {
                _config.ClickThrough = enabled;
                _window?.ToggleClickThrough();
            }
        };
        form.FrameRateChanged += (kind, fps) =>
        {
            _config.FrameRates[kind.ToString()] = fps;
            ApplyFrameRates();
            UpdateTimerInterval();
        };

        if (form.ShowDialog() == DialogResult.OK)
        {
            _config.PackPath = form.ResultConfig.PackPath;
            _config.HotkeyEnabled = form.ResultConfig.HotkeyEnabled;
            _config.ClickThrough = form.ResultConfig.ClickThrough;
            _config.FrameRates = new Dictionary<string, int>(form.ResultConfig.FrameRates, StringComparer.OrdinalIgnoreCase);
            _config.StartLines = new List<EventLine>(form.ResultConfig.StartLines);
            _config.ClickLines = new List<EventLine>(form.ResultConfig.ClickLines);
            _config.DragLines = new List<EventLine>(form.ResultConfig.DragLines);

            _input?.SetHotkeyEnabled(_config.HotkeyEnabled);
            ApplyFrameRates();
            UpdateTimerInterval();
            SaveConfig();
        }
    }

    private void ApplyFrameRates()
    {
        MascotPack? pack = _pet.Pack;
        if (pack is null)
        {
            return;
        }

        for (int i = 0; i < pack.Animations.Count && i < AnimationKinds.Count; i++)
        {
            AnimationKind kind = (AnimationKind)i;
            if (_config.FrameRates.TryGetValue(kind.ToString(), out int fps) && fps != pack.Animations[i].FrameRate)
            {
                pack.SetFrameRate(kind, fps);
            }
        }
    }

    private void OnPackDropped(string path) => LoadPack(path);

    private void OnTimer(object? sender, EventArgs e)
    {
        if (_window is null)
        {
            return;
        }

        MascotAnimation anim = CurrentAnimation();
        MascotRuntime.Tick(_pet);

        if (_bubble.IsVisible)
        {
            if (Environment.TickCount64 >= _bubbleHideAt)
            {
                _bubble.Hide();
            }
            else if (_pet.Pack is not null)
            {
                var origin = _window.Origin;
                _bubble.FollowPet(origin.X, origin.Y, _pet.Pack.FrameWidth, _pet.Pack.FrameHeight);
            }
        }

        MascotFrame? frame = MascotRuntime.CurrentFrame(_pet);
        if (frame is not null)
        {
            try
            {
                _window.Present(frame);
                _framesPresented++;

                if (MascotRuntime.ShouldReturnToIdle(anim, _framesPresented))
                {
                    MascotRuntime.SetAnimation(_pet, AnimationKind.Idle);
                    _framesPresented = 0;
                    UpdateTimerInterval();
                }
            }
            catch (InvalidOperationException)
            {
                _timer.Stop();
                MessageBox.Show("Layered window update failed.", "Mascot", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void OnPetClicked()
    {
        MascotPack? pack = _pet.Pack;
        if (pack is null)
        {
            return;
        }

        // While a sequential script is active (started by double-click), a single
        // click advances to the next line instead of picking a random phrase.
        if (_scriptId is not null)
        {
            AdvanceScript();
            return;
        }

        if ((int)AnimationKind.Click < pack.Animations.Count &&
            pack.Animations[(int)AnimationKind.Click].Frames.Count > 0)
        {
            MascotRuntime.SetAnimation(_pet, AnimationKind.Click);
            _framesPresented = 0;
            UpdateTimerInterval();
        }

        // Configured click lines (random enabled) take precedence; otherwise the pack phrase.
        if (_config.ClickLines.Any(static l => l.Enabled))
        {
            SpeakRandom(_config.ClickLines, pack, fallbackText: null, fallbackClip: null);
            return;
        }

        int? phraseId = MascotRuntime.PickPhrase(_pet, Random.Shared);
        AudioClip? clip = phraseId is null ? null : MascotRuntime.Voice(_pet, phraseId.Value);
        string? packText = phraseId is null || phraseId.Value >= pack.Phrases.Count
            ? null
            : pack.Phrases[phraseId.Value];
        Speak(packText, null, clip);
    }

    private void OnPetDoubleClicked()
    {
        MascotPack? pack = _pet.Pack;
        if (pack is null || pack.Scripts.Count == 0)
        {
            OnPetClicked();
            return;
        }

        _scriptId = pack.Scripts[0].Id;
        _scriptCursor = 0;
        AdvanceScript();
    }

    private void AdvanceScript()
    {
        MascotPack? pack = _pet.Pack;
        if (pack is null || _scriptId is null)
        {
            return;
        }

        ScriptLine? line = MascotRuntime.NextScriptLine(_pet, _scriptId, ref _scriptCursor);
        if (line is null)
        {
            _scriptId = null;
            OnPetClicked();
            return;
        }

        AudioClip? clip = line.Voice is int index && index >= 0 && index < pack.Audio.Count
            ? pack.Audio[index]
            : null;
        long duration = BubbleDurationMs;
        if (clip is not null)
        {
            double bytesPerSecond = clip.SampleRate * clip.Channels * (clip.BitsPerSample / 8.0);
            if (bytesPerSecond > 0)
            {
                duration = Math.Clamp((long)((clip.PcmData.LongLength / bytesPerSecond) * 1000) + 600, 2000, 10000);
            }
        }

        Speak(line.Text, null, clip, duration);
    }

    private void OnPetDragStarted()
    {
        SpeakRandom(_config.DragLines, _pet.Pack, fallbackText: null, fallbackClip: null);
    }

    /// <summary>
    /// Picks a random enabled line from <paramref name="lines"/> and speaks it. If none are
    /// enabled, falls back to the supplied pack text/clip (used for the click default).
    /// </summary>
    private void SpeakRandom(
        IReadOnlyList<EventLine> lines,
        MascotPack? pack,
        string? fallbackText,
        AudioClip? fallbackClip)
    {
        ArgumentNullException.ThrowIfNull(lines);

        EventLine? line = EventLine.PickEnabled(lines, Random.Shared);
        if (line is null)
        {
            if (fallbackText is null && fallbackClip is null)
            {
                return;
            }

            Speak(fallbackText, null, fallbackClip);
            return;
        }

        string? voiceFile = ResolveVoiceFile(line.Voice, pack);
        Speak(line.Text, voiceFile, null);
    }

    /// <summary>Resolves an external voice file relative to the config directory or pack root.</summary>
    private string? ResolveVoiceFile(string? configured, MascotPack? pack)
    {
        if (string.IsNullOrWhiteSpace(configured))
        {
            return null;
        }

        string path = configured.Trim();
        string[] candidates = Path.IsPathFullyQualified(path)
            ? new[] { path }
            : new[]
            {
                Path.Combine(Path.GetDirectoryName(_configPath) ?? AppContext.BaseDirectory, path),
                pack is null ? path : Path.Combine(_packPath ?? string.Empty, path),
                path,
            };

        foreach (string candidate in candidates)
        {
            try
            {
                if (File.Exists(candidate))
                {
                    return Path.GetFullPath(candidate);
                }
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or NotSupportedException)
            {
                // Ignore invalid path characters in user settings.
            }
        }

        return null;
    }

    private void Speak(string? text, string? voiceFile, AudioClip? clip, long durationMs = BubbleDurationMs)
    {
        MascotPack? pack = _pet.Pack;
        if (voiceFile is not null)
        {
            _audio.PlayFile(voiceFile);
        }
        else if (clip is not null)
        {
            _audio.Play(clip.SampleRate, clip.Channels, clip.BitsPerSample, clip.PcmData);
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            _bubble.Hide();
            return;
        }

        if (pack is not null)
        {
            ShowBubble(text, pack, durationMs);
        }
    }

    /// <summary>Shows the phrase as a comic bubble above the pet window.</summary>
    private void ShowBubble(string text, MascotPack pack, long durationMs = BubbleDurationMs)
    {
        if (_window is null)
        {
            return;
        }

        var origin = _window.Origin;
        _bubble.Show(text, origin.X, origin.Y, pack.FrameWidth, pack.FrameHeight);
        _bubbleHideAt = Environment.TickCount64 + durationMs;
    }

    private void UpdateTimerInterval()
    {
        int fps = Math.Max(1, CurrentAnimation().FrameRate);
        _timer.Interval = Math.Max(1, 1000 / fps);
    }

    private MascotAnimation CurrentAnimation()
    {
        MascotPack? pack = _pet.Pack;
        int index = (int)_pet.Current;
        if (pack is not null && index >= 0 && index < pack.Animations.Count)
        {
            return pack.Animations[index];
        }

        return new MascotAnimation(AnimationKind.Idle, 8, Array.Empty<MascotFrame>());
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_exiting)
        {
            _exiting = true;
            _timer.Stop();
            _timer.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
            _input?.Dispose();
            _window?.Dispose();
            _bubble.Dispose();
            _audio.Dispose();
        }

        base.Dispose(disposing);
    }
}
