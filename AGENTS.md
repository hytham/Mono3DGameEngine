# Instructions for coding agents

## Repository-local GameStudio skills

The GameStudio agent skills are committed in this repository under `.agents/skills/`; they are available to every agent that checks out this project. Do not fetch duplicate copies from an external registry. If your agent environment supports skill registration, register the following repository-local `SKILL.md` files as skills for this workspace. Otherwise, read the matching file before doing the related task.

- `.agents/skills/gamestudio-cli/SKILL.md` — entry point for any task using the GameStudio CLI.
- `.agents/skills/game-project-authoring/SKILL.md` — create or edit a game project, scene, object, component, or asset.
- `.agents/skills/game-build-package/SKILL.md` — validate, package, build, or inspect a game package.
- `.agents/skills/game-player-windows/SKILL.md` — publish or launch the Windows Player.

For CLI game tasks, read the GameStudio CLI skill first, then follow its links to the focused authoring, packaging, or Player skill as needed. If skills cannot be registered automatically, these files are the authoritative instructions; use their repository-relative paths rather than searching online for alternate versions.

## Build and run the CLI

Run commands from the repository root. The CLI is a project in this checkout; building it does not install a global `m3dgame` command. Build it with:

```powershell
dotnet build Mono3DGameEngine.GamePackage.Cli\Mono3DGameEngine.GamePackage.Cli.csproj
```

Run the CLI through `dotnet run` and inspect its current help before relying on command syntax:

```powershell
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- --help
```

For actual commands, pass arguments after `--`, for example:

```powershell
dotnet run --project Mono3DGameEngine.GamePackage.Cli -- validate <project-directory> --json
```

Read `GAME_STUDIO_CLI.md` for the canonical command syntax, project activation behavior, diagnostics, package format, and supported targets. The relevant skills provide task-specific workflows and validation steps. Use `--json` for machine-readable results and preserve/report errors rather than treating failed commands as success.

## Capability boundaries

- Use the CLI for supported project authoring and package operations; do not directly edit `.m3dgame` archives.
- A CLI Desktop build creates a `.m3dgame` package, not a game-specific executable. Publishing the separate Player is a distinct workflow.
- Package scenes are restricted to the documented `scene-json-v1` schema and components. Do not assume that engine C# APIs for meshes, materials, PBR, or additional light types are supported by the package Player.
- Follow the skills and `GAME_STUDIO_CLI.md` for current limitations; do not invent commands, component support, or build targets.
