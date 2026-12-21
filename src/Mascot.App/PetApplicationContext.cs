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
    private int _frameTicks;
    private bool _exiting;

    public PetApplicationContext(string[] args)
    {
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Mascot — no pack loaded",
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(),
        };

        _timer.Tick += OnTimer;
        LoadFromArgs(args);
    }

    private ContextMenuStrip BuildTrayMenu()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Choose pack…", null, (_, _) => ChoosePack());
        menu.Items.Add("Reload pack", null, (_, _) => ReloadPack());
        menu.Items.Add("Exit", null, (_, _) => Application.Exit());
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
            _input.ExitRequested += () => Application.Exit();

            _frameTicks = 0;
            int interval = Math.Max(1, 1000 / Math.Max(1, CurrentAnimation().FrameRate));
            _timer.Interval = interval;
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
        _frameTicks++;
        if (anim.PlayOnce && _pet.FrameIndex == anim.Frames.Count - 1 && _frameTicks >= anim.Frames.Count)
        {
            MascotRuntime.SetAnimation(_pet, AnimationKind.Idle);
            _frameTicks = 0;
            _timer.Interval = Math.Max(1, 1000 / Math.Max(1, CurrentAnimation().FrameRate));
        }

        MascotRuntime.Tick(_pet);
        MascotFrame? frame = MascotRuntime.CurrentFrame(_pet);
        if (frame is not null)
        {
            try
            {
                _window.Present(frame);
            }
            catch (InvalidOperationException)
            {
                _timer.Stop();
                _tray.ShowBalloonTip(5000, "Mascot", "Layered window update failed.", ToolTipIcon.Error);
            }
        }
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
