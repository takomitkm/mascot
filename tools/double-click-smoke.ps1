# Real double-click smoke: launch the published EXE with no TMP/TEMP override,
# with a single pack under packs/, and assert a visible MascotLayeredWindow.
$ErrorActionPreference = 'Stop'
$exe = Join-Path (Get-Location) 'artifacts/publish/Mascot-win-x64.exe'
$packDir = Join-Path (Get-Location) 'artifacts/publish/packs/demo'
New-Item -ItemType Directory -Force -Path $packDir | Out-Null
@'
{
  "schemaVersion": 1,
  "id": "smoke-pet",
  "title": "Smoke Pet",
  "frameSize": { "width": 16, "height": 16 },
  "animations": [ { "kind": "IDLE", "frameRate": 4, "frames": [ { "file": "sprites/idle_00.png" } ] } ],
  "audio": [],
  "phrases": [],
  "voiceMap": []
}
'@ | Set-Content -Path (Join-Path $packDir 'manifest.json') -Encoding UTF8 -NoNewline
Add-Type -AssemblyName System.Drawing
$bmp = [System.Drawing.Bitmap]::new(16,16,[System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
for ($y=0; $y -lt 16; $y++) { for ($x=0; $x -lt 16; $x++) { $bmp.SetPixel($x,$y,[System.Drawing.Color]::FromArgb(255,80,160,240)) } }
$sprites = Join-Path $packDir 'sprites'
New-Item -ItemType Directory -Force -Path $sprites | Out-Null
$bmp.Save((Join-Path $sprites 'idle_00.png'),[System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()

$psi = [System.Diagnostics.ProcessStartInfo]::new($exe)
$psi.UseShellExecute = $false
$psi.Environment.Remove('TMP')
$psi.Environment.Remove('TEMP')
$psi.Environment.Remove('TMPDIR')
$psi.Environment.Remove('MASCOT_PACK')
$p = [System.Diagnostics.Process]::Start($psi)
try {
    Start-Sleep -Seconds 4
    if ($p.HasExited) { throw "Mascot exited early with code $($p.ExitCode)" }
    $sig = @'
using System;
using System.Text;
using System.Runtime.InteropServices;
public static class MascotWinProbe {
    delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    public static bool HasVisible(uint pid) {
        bool found = false;
        EnumWindows((h, l) => {
            uint owner; GetWindowThreadProcessId(h, out owner);
            if (owner == pid) {
                var s = new StringBuilder(256); GetClassName(h, s, 256);
                if (s.ToString() == "MascotLayeredWindow" && IsWindowVisible(h)) found = true;
            }
            return !found;
        }, IntPtr.Zero);
        return found;
    }
}
'@
    Add-Type -TypeDefinition $sig
    if (-not [MascotWinProbe]::HasVisible([uint32]$p.Id)) { throw 'Visible MascotLayeredWindow not found' }
    Write-Host 'SMOKE PASS: process alive and visible MascotLayeredWindow present'
} finally {
    if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit(5000) | Out-Null }
}
