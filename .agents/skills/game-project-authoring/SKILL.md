---
name: game-project-authoring
description: Create or modify Mono3D GameStudio projects, scenes, game objects, components, and copied-in assets through the repository CLI. Use when asked to author the structure or supported scene content of a Mono3D game.
---

# Game project authoring

Run commands from the repository root. Check `GAME_STUDIO_CLI.md` for current details. Use the CLI to preserve project validation and file metadata rules instead of editing the package archive directly.

## Create a project

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- new <project-dir> --title "<title>" --id <reverse-dns-id>
```

Choose a project directory that does not contain files; `new` does not overwrite existing project content. The CLI creates `manifest.json` and the `scenes/main.json` entry scene. Supply an identifier controlled by the project owner rather than shipping the default `com.example` ID. Activate it once so subsequent commands can omit the project directory:

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- activate <project-dir>
```

Activation without a path selects the current working directory. The selected project persists across CLI processes for the current user; explicit project paths remain available when switching temporarily.

## Author scenes, objects, and lights

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene create <project-dir> <scene-name> [--entry]
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add <project-dir> <scene-name-or-scenes/path.json> --name <object-name> [--component camera|firstPersonCamera|primitiveRenderer|directionalLight] [--position x,y,z]
```

Example: create an entry scene, then add a camera, cube, and default directional light as separate objects:

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene create <project-dir> level-one --entry
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add <project-dir> level-one --name MainCamera --component camera --position 0,3,10
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add <project-dir> level-one --name Cube --component primitiveRenderer --position 0,0,0
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add <project-dir> level-one --name Sun --component directionalLight --position 0,5,0
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object component add <project-dir> level-one --object MainCamera --type firstPersonCamera
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object update <project-dir> level-one --name Cube --position 1,0,0 --rotation 0,45,0 --scale 2,2,2 --active true
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object remove <project-dir> level-one --name Cube
```

The package scene schema supports exactly `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`. CLI component commands create defaults: a 45-degree camera, a default first-person controller, a white cube, or a default directional light. The CLI currently cannot set component-specific properties or author point/spot lights. The validated `scene-json-v1` file format does allow camera `fieldOfViewDegrees`, `nearPlane`, and `farPlane`; first-person `moveSpeed` and `lookSpeed`; and primitive `primitive` (`cube`, `sphere`, `cylinder`, `cone`, `plane`), `color` (`#RRGGBB`), and `wireframe` fields. If the task needs these options, edit the project scene JSON using only those schema fields and run `validate`; do not edit the `.m3dgame` archive. Each object-add command creates one object with at most one component; use `scene object component add` to attach another supported, non-duplicate component. `scene object update` can rename an object and set position, rotation (Euler degrees), scale, and active state while preserving unspecified fields. The scene name can be a short name or a JSON path under `scenes/`. Invalid structure reports the scene path and, for JSON parse failures, line and byte position.

## Add assets and scripts

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- asset add <project-dir> <source-file> [--name <project-relative-path>]
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- script create <project-dir> <script-path.lua> [--template basic]
```

Asset files are copied under `assets/common/`; for a stable, readable project path, pass a `--name` such as `assets/common/textures/ui/logo.png`. Each CLI import receives a persistent asset ID and records its path, byte size, and SHA-256 in `.m3d-asset-catalog.json`. The catalog is project-only and excluded from packages, while imported asset files are packaged. Validation, `pack`, and Desktop `build` verify catalog paths and hashes. The CLI currently supports import only; the core catalog provides rename, ID/path resolution, and validation APIs but no separate listing method, and none of these management operations are exposed as CLI commands.

Scripts are Lua source templates only: the current Player has no Lua execution runtime and Desktop builds reject projects containing scripts. Do not add a script when the requested result must run in the current Player.

## Validate

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate <project-dir> --json
```

Require a successful validation before packaging. It also checks any asset catalog against imported files and hashes. Preserve diagnostics rather than suppressing them; CLI JSON errors are written to stderr with `ok: false` and a diagnostic code/message.
