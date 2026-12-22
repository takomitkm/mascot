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
    private MascotPet _pet = new();
    private LayeredWindow? _window;
    private WindowInput? _input;
    private string? _packPath;
    private int _framesPresented;
    private bool _exiting;

    public PetApplicationContext(string[] args)
    {
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Mascot — no pack loaded",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(ChoosePack, ReloadPack, ToggleClickThrough, () => Application.Exit()),
        };

        _timer.Tick += OnTimer;
        LoadFromArgs(args);
    }

    internal static ContextMenuStrip BuildTrayMenu(Action choosePack, Action reloadPack, Action toggleClickThrough, Action exit)
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Choose pack…", null, (_, _) => choosePack());
        menu.Items.Add("Reload pack", null, (_, _) => reloadPack());
        menu.Items.Add("Toggle click-through", null, (_, _) => toggleClickThrough());
        menu.Items.Add("Exit", null, (_, _) => exit());
        return menu;
    }

    private void LoadFromArgs(string[] args)
    {
        string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        AppConfig config = AppConfig.Load(Path.Combine(exeDir, "config.json"));
        string? pack = PackPathResolver.Resolve(args, config);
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
            _pet = new MascotPet();
            MascotRuntime.Init(_pet, pack);

            _input?.Dispose();
            _window?.Dispose();
            _window = new LayeredWindow(pack.FrameWidth, pack.FrameHeight, 200, 200);
            _input = new WindowInput(_window);
            _input.PackDropped += OnPackDropped;
            _input.ChoosePackRequested += ChoosePack;
            _input.ReloadRequested += ReloadPack;
            _input.Clicked += OnPetClicked;
            _input.ExitRequested += () => Application.Exit();

            _framesPresented = 0;
            UpdateTimerInterval();
            _timer.Start();
            _tray.Text = $"Mascot — {pack.Title}";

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

    private void ToggleClickThrough()
    {
        _window?.ToggleClickThrough();
    }

    private void OnPackDropped(string path) => LoadPack(path);

    private void ChoosePack()
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Choose a resource pack folder (must contain manifest.json)",
        };
        if (dialog.ShowDialog() == DialogResult.OK)
        {
            LoadPack(dialog.SelectedPath);
        }
    }

    private void ReloadPack()
    {
        if (_packPath is not null)
        {
            LoadPack(_packPath);
        }
        else
        {
            ChoosePack();
        }
    }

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
