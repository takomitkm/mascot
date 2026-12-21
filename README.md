# Mascot

A clean-room, resource-swappable desktop mascot framework.

- **Application layer:** C# / .NET (`net10.0-windows`)
- **System layer:** native Win32 through P/Invoke (layered window, per-pixel alpha, drag/hit-test)
- **Animation:** .NET timer drives a pure C# state machine; GDI+ only decodes PNG frames
- **Audio:** NAudio (`WaveOut` + `AudioFileReader`), external WAV clips
- **Resource packs:** external directories with PNG/WAV + `manifest.json`; **no assets are committed to this repository**

## Repository layout

```
src/Mascot.Core           pure state machine + framework types (no OS calls)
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

Tray menu: **Choose pack…**, **Toggle click-through**, **Reload pack**, **Exit**.
Left-drag moves the pet; right-click opens the menu.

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

## Clean-room note

This is an independent implementation of the *format contract* described in
`S:\apps\llm\agentwork\.tmp\craft-anything-eval\framework\mascot_framework.h`
(kept outside this repository). No original executable, decompiled code, or extracted
binary resource is consulted or redistributed.

## License

GPL-3.0-or-later. See [LICENSE](LICENSE).
