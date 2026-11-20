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

Choose a project directory that does not contain files; `new` does not overwrite existing project content. The CLI creates `manifest.json` and the `scenes/main.json` entry scene. Supply an identifier controlled by the project owner rather than shipping the default `com.example` ID.

## Author scenes and objects

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene create <project-dir> <scene-name> [--entry]
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add <project-dir> <scene-name-or-scenes/path.json> --name <object-name> [--component camera|firstPersonCamera|primitiveRenderer|directionalLight] [--position x,y,z]
```

Supported component types are exactly `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`. `primitiveRenderer` creates a cube with a default white color. The scene name can be a short scene name or a JSON path under `scenes/`. Validate after edits; invalid scene structure reports a diagnostic with the scene path and, for JSON parse failures, line and byte position.

## Add assets and scripts

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- asset add <project-dir> <source-file> [--name <project-relative-path>]
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- script create <project-dir> <script-path.lua> [--template basic]
```

Asset files are copied into the project and existing project files are not overwritten. Scripts are Lua source templates only: the current Player has no Lua execution runtime and Desktop builds reject projects containing scripts. Do not add a script when the requested result must run in the current Player.

## Validate

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate <project-dir> --json
```

Require a successful validation before packaging. Preserve diagnostics rather than suppressing them; CLI JSON errors are written to stderr with `ok: false` and a diagnostic code/message.
