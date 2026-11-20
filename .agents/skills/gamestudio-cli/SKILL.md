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

## Safe command sequence

1. Resolve the requested project directory and output paths. Avoid overwriting existing project contents; `new` requires a missing or empty directory.
2. Create or edit content using the documented commands. Use absolute paths when starting the Player.
3. Run `validate` before packaging or building. Use `--json` for machine-readable output; a failure is a nonzero process exit and emits a diagnostic on stderr.
4. Use `pack` for a general content archive or `build --target desktop` for a Desktop-compatible `.m3dgame` package. Inspect the result with `package inspect`.
5. Report exact output paths and any unsupported content or targets. Do not state that Lua scripts execute or that Browser/mobile targets are available.

Example from the repository root (PowerShell or shell path separators may differ by platform):

```text
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- new <project-dir> --title "My Game"
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate <project-dir> --json
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- build --target desktop <project-dir> <output.m3dgame> --json
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- package inspect <output.m3dgame> --json
```

## Constraints to keep explicit

- Current scene support is `scene-json-v1`; supported components are `camera`, `firstPersonCamera`, `primitiveRenderer`, and `directionalLight`.
- Desktop content must already be compiled `.xnb` under `content/desktop/Content/` or `content/common/Content/`.
- Lua source can be created and archived, but the Desktop Player cannot execute it; Desktop builds reject projects with scripts.
- The CLI build command writes a `.m3dgame` package. A separately published Player executable is needed to launch it.
- Unsupported build targets must be reported as unsupported, not silently mapped to Desktop.
