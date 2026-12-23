# Mascot

A resource-swappable desktop mascot framework.

- **Application layer:** C# / .NET (`net10.0-windows`)
- **System layer:** native Win32 through P/Invoke (layered window, per-pixel alpha, drag/hit-test)
- **Animation:** .NET timer drives a pure C# state machine; GDI+ only decodes PNG frames
- **Audio:** NAudio (`WaveOut` + `AudioFileReader`), external WAV clips and user-selected WAV/MP3 voice files
- **Resource packs:** external directories with PNG/WAV + `manifest.json`; **no assets are committed to this repository**

## Repository layout

```
src/Mascot.Core           pure state machine + core types (no OS calls)
src/Mascot.PackFormat     external pack manifest validation + PNG/WAV loading
src/Mascot.Platform.Windows  layered window, DIB renderer, Win32 P/Invoke, audio
src/Mascot.App            WinExe composition root: CLI/config pack resolution + tray icon
tools/make_sample_pack.py generates a tiny placeholder pack for testing (no real assets)
.github/workflows/ci.yml  language checks, tests, and single-file release build
```

## Build

Everything is built in GitHub Actions (no local SDK required). Push a `v*` tag to publish a
self-contained, single-file `Mascot-win-x64.exe` release asset.

## Run

`Mascot-win-x64.exe` is a no-install executable. It needs an **external resource pack**:

```bat
Mascot-win-x64.exe --pack "D:\pets\yui"
```

You can also drop a pack folder onto the EXE. Resolution order:

1. `--pack <path>` (or first positional argument)
2. `config.json` next to the EXE
3. `%APPDATA%\Mascot\config.json`
4. `MASCOT_PACK` environment variable
5. `packs/default` next to the EXE

Tray menu: **Settings…**, **Exit**. Right-click the pet: **Settings…**, **Exit**.
The Settings window lets you enable/disable the Alt+F9 click-through hotkey, toggle
click-through, adjust animation frame rates per animation, choose a resource pack, and
configure start / click / drag lines — each an ordered set of `{ text, voice }` entries
with an enable flag, one picked at random (KanMas3D-style `StartText%d / ClickText%d /
DragText%d` + external `.wav`/`.mp3` voice). Settings persist in `config.json` next to the EXE.
Left-drag moves the pet. A startup line (if configured) plays once when the pack loads.
Clicking shows a speech bubble with a configured click line (or, if none are enabled, the
pack's random phrase). Double-clicking a pack that defines `scripts[]` starts a sequential
dialogue: each click advances one line with its voice, looping at the end.

## Pack format

See [docs/PACK-FORMAT.md](docs/PACK-FORMAT.md). A pack is a directory:

```
<pack>/
  manifest.json
  sprites/...
  audio/...
```

Paths in the manifest are relative to the pack root and validated to prevent traversal.
No resources are included in this repository or in the release binary.

## License

GPL-3.0. See [LICENSE](LICENSE).
