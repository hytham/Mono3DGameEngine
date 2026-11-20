# GameStudio CLI Contract

The `Mono3DGameEngine.GamePackage.Cli` executable is evolving into the GameStudio CLI. The command host is intentionally thin: reusable project operations live in `Mono3DGameEngine.GameStudio.Core`, while package serialization and archive validation remain in `Mono3DGameEngine.GamePackage`.

## Project layout and metadata

A GameStudio project is a directory containing a root `manifest.json` and payload files. The project manifest uses the package v1 metadata shape, except `files` must be omitted or empty; the file list, kinds, sizes, and hashes are derived from the project directory when validating and packing.

```text
MyGame/
  manifest.json
  scenes/main.json
  scripts/        # optional Lua source; packaging is not execution support
  assets/common/  # optional target-neutral assets
  content/<target>/
```

`new` creates a minimal project with a `scenes/main.json` entry scene. The default game ID is `com.example.<normalized-title>`; users should replace this placeholder with an identifier they control before distribution. `validate` checks manifest structure and metadata, payload paths and kinds, derives file sizes and hashes for package validation, verifies the entry scene, and applies the same supported scene schema used by the Player. Script creation preserves Lua source and declares its runtime metadata; the Desktop Player still cannot execute scripts.

## Commands

Run commands from the repository using `dotnet run --project Mono3DGameEngine.GamePackage.Cli -- <command>`:

```text
m3dgame new <project-directory> [--title <title>] [--id <reverse-dns-id>] [--json]
m3dgame validate [project-directory] [--json]
m3dgame scene create <project-directory> <scene-name> [--entry] [--json]
m3dgame scene object add <project-directory> <scene-path> --name <name> [--component <type>] [--position x,y,z] [--json]
m3dgame script create <project-directory> <script-path.lua> [--template basic] [--json]
m3dgame asset add <project-directory> <source-file> [--name <project-relative-path>] [--json]
m3dgame pack <project-directory> <output.m3dgame> [--json]
m3dgame build --target desktop <project-directory> <output.m3dgame> [--json]
m3dgame package inspect <package.m3dgame> [--json]
m3dgame --help
```

`validate` defaults to the current working directory. Commands do not prompt. `new` can use a missing or empty directory and does not overwrite existing project files. Scene object components are limited to `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`, matching the current Player schema. A scene name argument may be a short name (stored as `scenes/<name>.json`) or an existing `.json` path under `scenes/`. Script and asset paths are constrained to their project roots and never overwrite existing files. `--json` may appear anywhere in a command and emits one JSON result or diagnostic record; successful human-readable output is also JSON for now.

## Diagnostics and process status

- `0`: command succeeded (including help).
- `1`: project, package, or file operation failed.
- `2`: invalid command syntax or unknown command.
- `M3D001`: command usage error.
- `M3D101`: invalid project or package metadata/content.
- `M3D102`: project path or filesystem operation failed.

JSON failures have this shape:

```json
{
  "ok": false,
  "diagnostic": {
	"code": "M3D101",
	"message": "...",
	"file": "scenes/main.json",
	"line": 4,
	"bytePosition": 8
  }
}
```

Success results have `ok: true` and a command-specific `result` object. Error `file`, `line`, and `bytePosition` fields are nullable; `line` and `bytePosition` use the zero-based offsets reported by `System.Text.Json`. Diagnostic codes and output fields are intended for scripts and agent workflows; messages are human-readable and may evolve. JSON is written as one record to standard output on success and standard error on failure.

## Build and target scope

`pack` creates the portable `.m3dgame` archive without applying target-specific restrictions. `build --target desktop` validates Desktop-compatible scenes/content and writes a Desktop-targeted `.m3dgame` package; it does not compile a native executable or run the MonoGame content importer. Desktop content must already be compiled `.xnb` files under `content/desktop/Content/` or `content/common/Content/`. The Desktop Player cannot execute Lua scripts, so Desktop builds reject projects containing scripts (use `pack` to archive script source). Browser, mobile, and vendor console Players and their target-specific content pipelines are not implemented; these targets are rejected explicitly rather than treated as successful builds.
