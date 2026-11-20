# Mono3D GameStudio Agent Skills

These repository-local Agent Skills teach compatible coding agents how to use the Mono3D GameStudio CLI to author, validate, package, and run games. Each skill is self-contained and uses the open `SKILL.md` format.

## Skills

- [GameStudio CLI workflow](gamestudio-cli/SKILL.md): choose the right command sequence, handle diagnostics, and route tasks to the focused skills.
- [Game project authoring](game-project-authoring/SKILL.md): create projects, scenes, objects, and assets using supported CLI operations.
- [Build and package games](game-build-package/SKILL.md): validate, package, build Desktop game packages, inspect outputs, and understand platform constraints.
- [Build and run the Windows Player](game-player-windows/SKILL.md): publish the Windows Player and launch a full-path `.m3dgame` package for testing.

The skills intentionally describe only capabilities available in this repository. Read `GAME_STUDIO_CLI.md` for the canonical command and package contract. The CLI's Desktop `build` output is a game package; it does not produce a per-game native executable. The Player is a separate executable that runs that package.
