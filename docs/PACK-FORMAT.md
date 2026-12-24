# Resource pack format (v1)

A pack is an **external directory** (never embedded into the EXE or committed to this repo):

```
<pack-root>/
  manifest.json
  sprites/idle_00.png
  sprites/walk_sheet.png
  audio/greeting.wav
```

## manifest.json

```json
{
  "schemaVersion": 1,
  "id": "demo-pet",
  "title": "Demo Pet",
  "frameSize": { "width": 96, "height": 96 },
  "animations": [
    {
      "kind": "IDLE",
      "frameRate": 8,
      "frames": [
        { "file": "sprites/idle_00.png" },
        { "file": "sprites/walk_sheet.png", "sheet": { "columns": 6, "rows": 7, "take": 42 } }
      ]
    },
    {
      "kind": "CLICK",
      "frameRate": 12,
      "playOnce": true,
      "frames": [ { "file": "sprites/click_00.png" } ]
    }
  ],
  "audio": [
    { "id": "greeting", "file": "audio/greeting.wav" }
  ],
  "phrases": ["greeting"],
  "voiceMap": [0],
  "scripts": [
    {
      "id": "balcony",
      "title": "Balcony scene",
      "lines": [
        { "text": "Romeo, Romeo...", "voice": 0 },
        { "text": "Juliet!" }
      ]
    }
  ]
}
```

### Fields

- `schemaVersion`: must be `1`.
- `id`: lowercase ASCII letters/digits/hyphens.
- `title`: display name.
- `frameSize`: logical frame size in pixels (1..4096).
- `animations[].kind`: one of `IDLE`, `WALK`, `CLICK`, `DANCE`, `SLEEP`, `HELD`.
- `animations[].frameRate`: 1..60; the host timer advances one frame every `1000/fps` ms.
- `animations[].playOnce`: host-level extension; after one pass, return to `IDLE`.
- `frames[].file`: path relative to the pack root; `.png` only.
- `frames[].sheet`: optional `{columns, rows, take}`; slices a spritesheet row-major into
  `columns × rows` cells of `frameSize`, taking the first `take` cells. Cells that are
  visually blank — their average alpha (alpha sum / `width × height × 255`) below 0.05,
  i.e. fully transparent or only a few residual pixels — are dropped so an animation never
  presents a blank or sliver frame (this fixes the "flicker" on compactly-authored sheets
  whose unused cells leave junk/empty tiles). If every taken cell were blank, one frame is
  kept so the animation is never empty.
- `audio[].id` / `audio[].file`: WAV path (`.wav` only), relative to the pack root.
- `phrases`: spoken text per phrase ID; shown in a speech bubble when clicked.
- `voiceMap`: array indexed by phrase ID, values are indices into `audio` (or `null`).
- `scripts` (optional): sequential dialogues triggered by double-clicking the pet.
  Each entry has an `id` (`[a-z0-9-]+`, unique), optional `title`, and a non-empty `lines[]`
  of `{ "text": "...", "voice": <audio index or null> }`. While a script is active, single
  clicks advance one line at a time in order and wrap around; loading another pack or
  double-clicking a pack without scripts falls back to normal random phrases.

## Path safety

All manifest paths are resolved against the normalized pack root. Absolute paths, rooted
paths, drive letters, `..` traversal, UNC paths, reparse points, and paths escaping the
pack root are rejected before any file is opened. Only `.png` and `.wav` extensions load.

## Generate a tiny test pack

```bat
python tools/make_sample_pack.py "D:\pets\demo"
```

This writes a 1-frame PNG and a short WAV plus a valid `manifest.json`; it contains no
third-party or copyrighted asset.
