---
name: game-build-package
description: Validate, package, inspect, and Desktop-build Mono3D GameStudio projects into .m3dgame files using the repository CLI. Use when asked to package a game, create a runnable Desktop package, inspect package contents, or check target compatibility.
---

# Build and package games

The terms **archive**, **Desktop game package**, and **Player executable** refer to different outputs. `pack` creates a general `.m3dgame` archive. `build --target desktop` validates current Desktop restrictions and creates a Desktop-targeted `.m3dgame` package. Neither command compiles a game-specific native executable; use the separate Windows Player workflow to run a package.

## Build sequence

If you have not already selected the project, activate it with `dotnet run --project Mono3DGameEngine.GamePackage.Cli -- activate <project-dir>`. The selection persists across CLI processes for the current user. After activation, omit `<project-dir>` from validation, pack, and Desktop build commands; explicit paths remain supported.

1. Validate the project:

   ```text
   dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate [project-dir] --json
   ```

2. Select the output based on the request:

   ```text
   dotnet run --project Mono3DGameEngine.GamePackage.Cli -- pack [project-dir] <output.m3dgame> --json
   dotnet run --project Mono3DGameEngine.GamePackage.Cli -- build --target desktop [project-dir] <output.m3dgame> --json
   ```

   Use `pack` for a general content archive. Use Desktop `build` for a package intended for the current Desktop Player. It rejects scripts and platform-incompatible content. Both operations validate any asset catalog; imported files are included, but the project-only catalog is not.

3. Inspect the result:

   ```text
   dotnet run --project Mono3DGameEngine.GamePackage.Cli -- package inspect <output.m3dgame> --json
   ```

4. Report the exact package path and whether it is a general archive or Desktop-targeted build.

## Desktop limits

- Desktop `.xnb` content must already exist under `content/desktop/Content/` or `content/common/Content/`. The command does not run MonoGame's content importer.
- Package scenes use the restricted `scene-json-v1` schema; engine C# features such as PBR materials, mesh rendering, point/spot lights, and shadows are not thereby available to the package Player.
- Lua files can be archived with `pack`, but Desktop `build` rejects them because the Player cannot execute Lua.
- Browser, mobile, and vendor console targets are not supported. Do not represent an unsupported target as a successful build.
- A `.m3dgame` file is data, not a standalone executable. See [game-player-windows](../game-player-windows/SKILL.md) to publish the Player and launch the package on Windows.
