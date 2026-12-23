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
    private readonly string _configPath;
    private AppConfig _config;
    private MascotPet _pet = new();
    private LayeredWindow? _window;
    private WindowInput? _input;
    private string? _packPath;
    private int _framesPresented;
    private bool _exiting;

    public PetApplicationContext(string[] args)
    {
        string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        _configPath = Path.Combine(exeDir, "config.json");
        _config = AppConfig.Load(_configPath);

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

    /// <summary>Tray context menu: Settings and Exit.</summary>
    internal static ContextMenuStrip BuildTrayMenu(Action openSettings, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Settings…", null, (_, _) => openSettings());
        menu.Items.Add("Exit", null, (_, _) => exit());
        return menu;
    }

    private void LoadFromArgs(string[] args)
    {
        string? pack = PackPathResolver.Resolve(args, _config);
        if (pack is null)
        {
            _tray.ShowBalloonTip(
                5000,
                "Mascot",
                "No resource pack. Drop a pack folder on the EXE or use --pack <path>.",
                ToolTipIcon.Warning);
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
            _window = new LayeredWindow(pack.FrameWidth, pack.FrameHeight, 200, 200);
            if (_config.ClickThrough)
            {
                _window.ToggleClickThrough();
            }

            _input = new WindowInput(_window, _config.HotkeyEnabled);
            _input.PackDropped += OnPackDropped;
            _input.SettingsRequested += OpenSettings;
            _input.Clicked += OnPetClicked;
            _input.ExitRequested += () => Application.Exit();

            _framesPresented = 0;
            ApplyFrameRates();
            UpdateTimerInterval();
            _timer.Start();
            _tray.Text = $"Mascot — {pack.Title}";
            SaveConfig();

            MascotFrame? frame = MascotRuntime.CurrentFrame(_pet);
            if (frame is not null)
            {
                _window.Present(frame);
            }
        }
        catch (Exception ex) when (ex is PackValidationException or IOException or UnauthorizedAccessException)
        {
            _timer.Stop();
            _tray.ShowBalloonTip(5000, "Mascot — pack error", ex.Message, ToolTipIcon.Error);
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
            foreach (var (kind, fps) in form.ResultConfig.FrameRates)
            {
                _config.FrameRates[kind] = fps;
            }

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
                _tray.ShowBalloonTip(5000, "Mascot", "Layered window update failed.", ToolTipIcon.Error);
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

        if ((int)AnimationKind.Click < pack.Animations.Count &&
            pack.Animations[(int)AnimationKind.Click].Frames.Count > 0)
        {
            MascotRuntime.SetAnimation(_pet, AnimationKind.Click);
            _framesPresented = 0;
            UpdateTimerInterval();
        }

        AudioClip? voice = MascotRuntime.Voice(_pet, 0);
        if (voice is not null)
        {
            _audio.Play(voice.SampleRate, voice.Channels, voice.BitsPerSample, voice.PcmData);
        }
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
            _input?.Dispose();
            _window?.Dispose();
            _audio.Dispose();
            _tray.Visible = false;
            _tray.Dispose();
        }

        base.Dispose(disposing);
    }
}
