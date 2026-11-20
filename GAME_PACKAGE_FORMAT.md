# Game Package Format (Draft v1)

**Status:** Draft v1. The platform-neutral reader/writer, GameStudio project
creation/validation and pack CLI, DesktopGL package Player, and focused tests are implemented.

This document defines the first portable game-package contract for Mono3DGameEngine
Players. A package is content consumed by a Player, not an executable containing
the engine or platform host.

## Goals

- One package format readable by desktop, browser, and mobile Players.
- Package assets, scenes, scripts, and game data together.
- Permit target-specific compiled content without duplicating common files.
- Reject malformed or incompatible packages before launching a game.
- Keep the archive reader independent of MonoGame and Player platform APIs.

## Container

- File extension: `.m3dgame`.
- Container: ZIP archive; the extension is not a substitute for validating the
  archive structure.
- ZIP entries may use `Store` or `Deflate`; encrypted entries are unsupported.
- Writers sort payload entries and the manifest file list by ordinal path,
  write `manifest.json` last, use compact JSON with the property order shown
  below, and set ZIP timestamps to `1980-01-01T00:00:00Z`. This makes output
  stable for the same writer and compression runtime.
- `manifest.json` must exist at the archive root and use UTF-8 JSON.
- Every payload file must be listed in the manifest. Directory entries are
  optional and are not payload files.
- V1 packages contain no native executables, managed assemblies, or Lua
  bytecode.

Example:

```text
manifest.json
scenes/main.json
scripts/common/bootstrap.lua
assets/common/ui/title.png
content/common/Content/Shared.xnb
content/desktop/Content/Platform.xnb
```

`scenes/` and `scripts/` contain portable game data and Lua source.
`assets/common/` contains target-neutral files. Files under
`content/<target>/` are compiled/imported content for a Player target. The
reserved target name `common` supplies fallback content; an exact target match
takes precedence over a common file with the same logical path. Target names
are lowercase identifiers chosen by the Player, not operating-system names.

## Manifest

The root manifest has this v1 shape:

```json
{
  "formatVersion": 1,
  "game": {
    "id": "com.example.mygame",
    "title": "My Game",
    "version": "1.0.0"
  },
  "runtimeApi": {
    "minimum": "1.0.0",
    "maximumExclusive": null
  },
  "entryScene": "scenes/main.json",
  "scriptRuntime": {
    "id": "lua",
    "apiVersion": 1
  },
  "requiredCapabilities": [],
  "files": [
    {
      "path": "scenes/main.json",
      "kind": "scene",
      "sizeBytes": 120,
      "sha256": "<64 lowercase hexadecimal characters>"
    }
  ]
}
```

Requirements:

- `formatVersion` is an integer. A Player must reject unsupported future
  versions instead of guessing how to interpret them.
- `game.id` is a stable reverse-DNS identifier. `game.version`,
  `runtimeApi.minimum`, and a non-null `runtimeApi.maximumExclusive` use
  Semantic Versioning 2.0.0.
- `entryScene` names a listed file whose `kind` is `scene`.
- `scriptRuntime` is required when the package contains scripts. V1 supports
  Lua source (`.lua`) only; `apiVersion` versions the engine bindings available
  to scripts, not the Lua VM implementation.
- `requiredCapabilities` lists engine capabilities that a Player must check
  before launch.
- `files` lists each payload entry exactly once. `path` is its normalized
  archive path, `kind` is one of `scene`, `script`, `asset`, `content`, or
  `data`, `sizeBytes` is the uncompressed byte count, and `sha256` is the
  SHA-256 digest of the uncompressed bytes.
- Paths use `/`, are relative to the archive root, and cannot contain empty,
  `.` or `..` segments, a root prefix, a backslash, a colon, NUL, or control
  characters. Reject duplicate paths and paths that collide under
  case-insensitive comparison.
- All listed files must exist, and all payload files must be listed. The
  manifest itself is excluded from `files`.
- Reject symbolic links and special-file entries; only regular file payloads
  are supported.
- Reject NUL and control characters and `:` in paths, in addition to the path
  rules above.

## Loading and validation

The package reader validates the manifest and archive index before exposing
payloads, then checks each file's size and digest before returning its content.
It must not extract entries to paths supplied by the archive. Players apply
platform-appropriate limits for archive size, entry count, individual file
size, and total uncompressed size.

The reader's configurable default limits are 1 GiB per archive, 4 MiB for the
manifest, 100,000 ZIP entries (including directories and the manifest), 512
MiB per payload file, and 4 GiB total uncompressed payload. Players should
override these with tighter limits where their platform requires them.

Checksums detect corruption; they do not prove who produced a package. V1 does
not define signatures or a distribution trust model. Players must treat
unsigned packages as untrusted and must not load executable assemblies from
them. Lua execution must use an allowlisted game API and must not have direct
access to host filesystem, process, or network APIs. Any future access requires
an explicit capability and permission model.

## Runtime and platform notes

The package format is platform-neutral, but compiled assets need not be.
Players select files from their exact target namespace and fall back to
`common`. The packer must preserve the logical content paths expected by the
Runtime's asset loader.

The current `ResourceManager` uses MonoGame `ContentManager`, so package
mounting needs an adapter or a safe per-Player content cache. This is a Player
integration concern, not a dependency of the archive format.

The current `LuaScript` implementation is a placeholder rather than a real
Lua VM. Package reading can preserve Lua source, but executing it requires a
separate interpreter integration and script API review.

## Project directory and pack command

The pack command takes a project directory containing a root `manifest.json`
and payload files. The project manifest contains package metadata but omits
`files` (or sets it to an empty array); the packer derives file paths, kinds,
sizes, and hashes from the directory contents.

```text
MyGame/
  manifest.json
  scenes/main.json
  assets/common/ui/title.png
  content/desktop/Content/Shared.xnb
  content/common/Content/Shared.xnb
```

Payload kinds are derived from paths: `scenes/` is `scene`, Lua files under
`scripts/` are `script`, `assets/common/` is `asset`, `content/` is `content`,
and other paths are `data`. Symbolic links and reparse points are rejected.

```bash
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- \
  pack ./Samples/MinimalGame ./MinimalGame.m3dgame
dotnet run --project Mono3DGameEngine.Player -- \
  "<full-path-to-MinimalGame.m3dgame>"
```

## Desktop scene JSON v1

The first Desktop Player accepts a deliberately small, data-only scene format.
Unknown properties and component types are rejected rather than ignored.
Position and scale are three-number arrays; `rotationEulerDegrees` is in degrees.
All object and component fields other than `name`, scene `objects`, and component
`type` are optional.

```json
{
  "name": "main",
  "objects": [
    {
      "name": "MainCamera",
      "transform": {
        "position": [0, 3, 10],
        "rotationEulerDegrees": [0, 0, 0],
        "scale": [1, 1, 1]
      },
      "components": [
        { "type": "camera", "fieldOfViewDegrees": 45 },
        { "type": "firstPersonCamera" }
      ]
    },
    {
      "name": "Cube",
      "transform": { "position": [0, 1, 0] },
      "components": [
        { "type": "primitiveRenderer", "primitive": "cube", "color": "#FF0000" }
      ]
    }
  ]
}
```

Supported component types are `camera`, `firstPersonCamera`,
`primitiveRenderer`, and `directionalLight`. Primitive types are `cube`,
`sphere`, `cylinder`, `cone`, and `plane`; colors use `#RRGGBB`. Scene files
are limited to 4 MiB, 10,000 objects, and 32 components per object. Lua scripts
can be packed, but this Player rejects packages containing them until a real
Lua runtime is integrated.

The Desktop Player provides Runtime API `1.0.0` and the
`desktop-player`/`scene-json-v1` capabilities. Desktop content is selected from
`content/desktop/` with `content/common/` fallback, mounted in a private
temporary `Content` directory, and must use `.xnb` files under `Content/`.
Other asset and data files remain packaged but are not yet exposed through a
package-aware Runtime resource API.

## Out of scope for v1

- Native or managed game code inside packages.
- Package signing, encryption, patch/delta packages, and remote distribution.
- A universal console target; console content targets require vendor-specific
  Player integrations.
- A fixed list of platform target identifiers or a content-pipeline build
  command.

## Implementation sequence

1. [x] Implement the platform-neutral `GamePackage` library for manifest
   parsing, validation, archive reading, and deterministic writing.
2. [x] Add focused tests for valid round trips, unsupported versions, missing
   or unlisted entries, path traversal, case-collisions, size limits, and hash
   mismatches.
3. [x] Add a pack command and a desktop Player that mounts a package and
   launches its entry scene.
4. Add browser and mobile Player adapters using the same format, then define
   console-specific adapters against supported vendor platforms.
