---
name: gamestudio-cli
description: Use the Mono3D GameStudio CLI in this repository to create or edit a game project, validate it, package or build a Desktop game, inspect package output, or prepare a game for the Player. Use when an agent needs to make game content through CLI commands rather than hand-editing package archives.
---

# GameStudio CLI workflow

Use this skill when asked to create or modify a game with the repository's CLI. The CLI and package format are evolving; inspect `GAME_STUDIO_CLI.md` and `dotnet run --project Mono3DGameEngine.GamePackage.Cli -- --help` if syntax is uncertain. Do not invent unsupported commands or claim that a package build creates a native game executable.

## Choose the focused workflow

- Project, scene, object, or asset authoring: follow [game-project-authoring](../game-project-authoring/SKILL.md).
- Validate, package, or Desktop build: follow [game-build-package](../game-build-package/SKILL.md).
- Publish the Windows Player or launch a package for testing: follow [game-player-windows](../game-player-windows/SKILL.md).

## Activate a project

After creating a project, activate it once so subsequent commands do not need the project-directory argument:

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- new <project-dir> --title "My Game" --id com.example.mygame
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- activate <project-dir>
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate --json
```

`activate` without a path selects the current working directory. Activation validates the project and persists its absolute path for later CLI processes under the current user's local application data. A later `activate` replaces the selected project. Commands still accept explicit project paths, which override the active project. `new` always requires its destination and does not implicitly activate it. If no project is active, activate one or provide an explicit project path.

## Supported authoring workflow

Run these commands from the repository root; after activation, omit the project-directory argument as shown. Explicit project paths remain supported:

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- new <project-dir> --title "My Game" --id com.example.mygame
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- activate <project-dir>
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene create level-one --entry
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add level-one --name MainCamera --component camera --position 0,3,10
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add level-one --name Ground --component primitiveRenderer --position 0,-1,0
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object add level-one --name Sun --component directionalLight --position 0,5,0
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object component add level-one --object MainCamera --type firstPersonCamera
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- scene object update level-one --name Ground --position 0,-2,0 --scale 4,1,4
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate --json
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- build --target desktop <output.m3dgame> --json
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- package inspect <output.m3dgame> --json
```

A short scene name resolves to `scenes/<name>.json`. `scene create --entry` selects the scene as the project's entry scene. Each `scene object add` creates one new object and can attach at most one component; use `scene object component add` to attach another supported component to an existing object. `scene object update` changes only the supplied rename, position, rotation (Euler degrees), scale, and active fields. `scene object remove` deletes the selected object. Supported component names are `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`; CLI component commands create defaults. The validated scene JSON schema also supports camera FOV/near/far settings, first-person movement/look speeds, and primitive shape/color/wireframe settings. Edit those fields in the project scene JSON (not a package archive), then run `validate --json`. A directional light is default-only in this schema; point/spot lights, meshes, and materials are not supported package-scene components.

`asset add` copies source bytes under `assets/common/` and creates a project-only catalog record with a stable ID, byte size, and SHA-256. Catalog validation runs during `validate`, `pack`, and `build`; the catalog is not shipped, but imported files are. The CLI currently has no asset rename or list command.

Use [game-project-authoring](../game-project-authoring/SKILL.md) for additional authoring details and [game-build-package](../game-build-package/SKILL.md) for build constraints. Use absolute package paths when starting the Player.

## Current limitations and broader goal

This repository currently provides an early authoring CLI, not a complete game-studio editor. The engine's code-facing runtime API has additional rendering features (including `MeshRenderer`/materials, the built-in forward PBR effect, point/spot lights, shadows, culling, and opaque/transparent render ordering), but these are not exposed by the package scene schema or loaded by the current package Player. Do not promise those capabilities in CLI-authored packages. The package schema also has some validated scene JSON properties not surfaced as CLI options; use only the documented fields and validate after editing. Treat unsupported behavior as a feature gap rather than claiming arbitrary JSON is supported; runtime/package support requires coordinated schema, loader, CLI, and Player work.

When a requested task needs missing authoring or runtime features, state the gap clearly and identify the required CLI and Player work instead of silently omitting that game behavior.

## Safe build sequence

1. Resolve project and output paths; `new` requires a missing or empty directory and does not overwrite existing project contents.
2. Author supported content using the commands above.
3. Run `validate` before packaging or building. Use `--json` for machine-readable output; failures exit nonzero and write diagnostics to stderr.
4. Use `pack` for a general content archive or `build --target desktop` for a Desktop-compatible `.m3dgame` package. Inspect the result with `package inspect`.
5. Report exact output paths and unsupported content or targets. Do not claim Lua execution or Browser/mobile support.

## Constraints to keep explicit

- Current package scene support is `scene-json-v1`; components are `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`. Some camera and primitive settings are schema-supported but not CLI flags; point/spot lights, meshes, and materials are not package-scene features.
- `asset add` imports files to `assets/common/` and records persistent IDs and hashes in a project-only catalog; the CLI does not yet expose catalog listing or rename operations.
- Desktop content must already be compiled `.xnb` under `content/desktop/Content/` or `content/common/Content/`.
- Lua source can be created and archived, but the Desktop Player cannot execute it; Desktop builds reject projects with scripts.
- The CLI build command writes a `.m3dgame` package. A separately published Player executable is needed to launch it.
- Unsupported build targets must be reported as unsupported, not silently mapped to Desktop.
