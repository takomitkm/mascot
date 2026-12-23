#!/usr/bin/env python3
"""Generate a tiny placeholder resource pack (no third-party assets).

Usage: python tools/make_sample_pack.py <output-directory>
"""
from __future__ import annotations

import json
import math
import struct
import sys
import zlib
from pathlib import Path


def png_solid(path: Path, size: int, rgb: tuple[int, int, int]) -> None:
    """Write a minimal RGBA PNG with one solid, opaque color."""
    raw = bytearray()
    for _ in range(size):
        raw.append(0)  # filter type: none
        row = bytearray()
        for _ in range(size):
            row.extend(bytes((*rgb, 255)))
        raw.extend(row)

    def chunk(tag: bytes, data: bytes) -> bytes:
        return (
            struct.pack(">I", len(data))
            + tag
            + data
            + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
        )

    ihdr = struct.pack(">IIBBBBB", size, size, 8, 6, 0, 0, 0)
    png = (
        b"\x89PNG\r\n\x1a\n"
        + chunk(b"IHDR", ihdr)
        + chunk(b"IDAT", zlib.compress(bytes(raw)))
        + chunk(b"IEND", b"")
    )
    path.write_bytes(png)


def wav_sine(path: Path, sample_rate: int = 8000, seconds: float = 0.2) -> None:
    """Write a short 16-bit mono PCM sine wave."""
    count = int(sample_rate * seconds)
    samples = b"".join(
        struct.pack("<h", int(4000 * math.sin(2 * math.pi * 440 * i / sample_rate)))
        for i in range(count)
    )
    header = b"RIFF" + struct.pack("<I", 36 + len(samples)) + b"WAVE"
    header += b"fmt " + struct.pack("<IHHIIHH", 16, 1, 1, sample_rate, sample_rate * 2, 2, 16)
    header += b"data" + struct.pack("<I", len(samples))
    path.write_bytes(header + samples)


def main() -> int:
    if len(sys.argv) != 2:
        print(__doc__)
        return 2
    root = Path(sys.argv[1]).resolve()
    (root / "sprites").mkdir(parents=True, exist_ok=True)
    (root / "audio").mkdir(parents=True, exist_ok=True)
    png_solid(root / "sprites" / "idle_00.png", 16, (80, 160, 240))
    png_solid(root / "sprites" / "walk_00.png", 16, (240, 160, 80))
    wav_sine(root / "audio" / "beep.wav")
    manifest = {
        "schemaVersion": 1,
        "id": "sample-pet",
        "title": "Sample Pet",
        "frameSize": {"width": 16, "height": 16},
        "animations": [
            {
                "kind": "IDLE",
                "frameRate": 4,
                "frames": [{"file": "sprites/idle_00.png"}],
            },
            {
                "kind": "WALK",
                "frameRate": 8,
                "frames": [{"file": "sprites/walk_00.png"}],
            },
        ],
        "audio": [{"id": "beep", "file": "audio/beep.wav"}],
        "phrases": ["beep"],
        "voiceMap": [0],
        "scripts": [
            {
                "id": "demo",
                "title": "Demo script",
                "lines": [
                    {"text": "beep", "voice": 0},
                    {"text": "beep again"},
                ],
            }
        ],
    }
    (root / "manifest.json").write_text(
        json.dumps(manifest, indent=2) + "\n", encoding="utf-8"
    )
    print(f"Wrote sample pack to {root}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
