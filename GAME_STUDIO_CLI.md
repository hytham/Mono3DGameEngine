# GameStudio CLI Contract

The `Mono3DGameEngine.GamePackage.Cli` executable is evolving into the GameStudio CLI. The command host is intentionally thin: reusable project operations live in `Mono3DGameEngine.GameStudio.Core`, while package serialization and archive validation remain in `Mono3DGameEngine.GamePackage`.

## Project layout and metadata

A GameStudio project is a directory containing a root `manifest.json` and payload files. The project manifest uses the package v1 metadata shape, except `files` must be omitted or empty; the file list, kinds, sizes, and hashes are derived from the project directory when validating and packing.

```text
MyGame/
  manifest.json
  scenes/main.json
  scripts/        # optional Lua source; packaging is not execution support
  assets/common/  # optional target-neutral assets imported by the CLI
  content/<target>/
  .m3d-asset-catalog.json  # project-only catalog, created when assets are imported
```

`new` creates a minimal project with a `scenes/main.json` entry scene. The default game ID is `com.example.<normalized-title>`; users should replace this placeholder with an identifier they control before distribution. `validate` checks manifest structure and metadata, payload paths and kinds, derives file sizes and hashes for package validation, verifies the entry scene, validates any asset catalog, and applies the same supported scene schema used by the Player. `asset add` copies bytes under `assets/common/` and records a persistent asset ID, size, and SHA-256 in the project-only catalog; the catalog itself is excluded from packages. Script creation preserves Lua source and declares its runtime metadata; the Desktop Player still cannot execute scripts.

## Active project

`activate [project-directory]` validates and selects a project for subsequent CLI commands. With no directory argument, it activates the current working directory. The selection is persisted in the current user's local application data and remains active across separate CLI processes until another project is activated. Commands that take a project directory accept it as optional after activation; explicit project paths continue to work and override the active selection. `new` still requires a destination and does not implicitly activate it. If no project is active, project-editing commands without an explicit path return a diagnostic instructing the user to run `activate`.

```text
m3dgame activate ./MyGame
m3dgame scene create level-two --entry
m3dgame scene object add level-two --name Player --component camera --position 0,3,10
m3dgame validate --json
m3dgame build --target desktop ./MyGame.m3dgame --json
```

## Commands

Run commands from the repository using `dotnet run --project Mono3DGameEngine.GamePackage.Cli -- <command>`:

```text
m3dgame new <project-directory> [--title <title>] [--id <reverse-dns-id>] [--json]
m3dgame activate [project-directory] [--json]
m3dgame validate [project-directory] [--json]
m3dgame scene create [project-directory] <scene-name> [--entry] [--json]
m3dgame scene object add [project-directory] <scene-path> --name <name> [--component <type>] [--position x,y,z] [--json]
m3dgame scene object update [project-directory] <scene-path> --name <name> [--rename <new-name>] [--position x,y,z] [--rotation x,y,z] [--scale x,y,z] [--active true|false] [--json]
m3dgame scene object remove [project-directory] <scene-path> --name <name> [--json]
m3dgame scene object component add [project-directory] <scene-path> --object <name> --type <component-type> [--json]
m3dgame script create [project-directory] <script-path.lua> [--template basic] [--json]
m3dgame asset add [project-directory] <source-file> [--name <project-relative-path>] [--json]
m3dgame pack [project-directory] <output.m3dgame> [--json]
m3dgame build --target desktop [project-directory] <output.m3dgame> [--json]
m3dgame package inspect <package.m3dgame> [--json]
m3dgame --help
```

`validate` uses the active project when no path is specified, or the current working directory if no project has been activated. Commands do not prompt. `new` can use a missing or empty directory and does not overwrite existing project files. Scene object components are limited to `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`, matching the current Player schema. The CLI component commands create defaults and do not expose component-specific options. The validated `scene-json-v1` format additionally allows camera `fieldOfViewDegrees`, `nearPlane`, and `farPlane`; first-person camera `moveSpeed` and `lookSpeed`; and primitive renderer `primitive` (`cube`, `sphere`, `cylinder`, `cone`, or `plane`), `color` (`#RRGGBB`), and `wireframe`. These schema-supported properties can be edited in the project scene JSON and checked with `validate`; this is not extra CLI command syntax. Directional-light component properties are not configurable in this schema.
`scene object add` creates an object with at most one component; `scene object component add` attaches another supported component to an existing object and rejects duplicate component types. `scene object update` can rename an object, set its position, Euler rotation in degrees, scale, or active state; omitted fields remain unchanged. `scene object remove` deletes the named object. Object names must uniquely identify an object in that scene for update, removal, or component addition. The CLI cannot remove components or configure light properties, author point/spot lights, meshes, or materials. Asset paths are constrained to `assets/common/`; imports are copied, cataloged, and never overwrite existing project files. The current CLI exposes `asset add` only (no asset rename/list command). A scene name argument may be a short name (stored as `scenes/<name>.json`) or an existing `.json` path under `scenes/`. Script paths are constrained to the project root and never overwrite existing files. `--json` may appear anywhere in a command and emits one JSON result or diagnostic record; successful human-readable output is also JSON for now.

## Diagnostics and process status

- `0`: command succeeded (including help).
- `1`: project, package, or file operation failed.
- `2`: invalid command syntax or unknown command.
- `M3D001`: command usage error.
- `M3D101`: invalid project or package metadata/content.
- `M3D102`: project path or filesystem operation failed.
- `M3D103`: a command needs an active project, but none has been activated.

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

`pack` creates the portable `.m3dgame` archive without applying target-specific restrictions. `build --target desktop` validates Desktop-compatible scenes/content and writes a Desktop-targeted `.m3dgame` package; it does not compile a native executable or run the MonoGame content importer. Desktop content must already be compiled `.xnb` files under `content/desktop/Content/` or `content/common/Content/`. Imported asset files are included in packages, while `.m3d-asset-catalog.json` remains project-only; validation, packing, and Desktop builds check catalog entries against the files and hashes. The Desktop Player cannot execute Lua scripts, so Desktop builds reject projects containing scripts (use `pack` to archive script source). The engine's broader C# runtime API includes mesh/material rendering, PBR shaders, multiple light types, shadows, and render ordering/culling, but these are not currently authorable through `scene-json-v1` or loaded as components by the package Player. Browser, mobile, and vendor console Players and their target-specific content pipelines are not implemented; these targets are rejected explicitly rather than treated as successful builds.
