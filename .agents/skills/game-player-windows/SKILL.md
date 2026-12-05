---
name: game-player-windows
description: Publish the Mono3D Desktop Player as a Windows executable and run a .m3dgame package for local testing. Use when asked to launch a built game, create a runnable Windows Player distribution, or smoke-test a Desktop package.
---

# Build and run the Windows Player

The Player is a reusable executable that loads a `.m3dgame` package supplied as its sole argument. It is not created by the CLI's `build` command, which outputs only the game package. Follow [game-build-package](../game-build-package/SKILL.md) to make a Desktop package first.

## Publish for Windows x64

From the repository root, publish the Player with its runtime and native dependencies:

```powershell
dotnet publish Mono3DGameEngine.Player\Mono3DGameEngine.Player.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=false -o artifacts\player-win-x64
```

Keep the entire publish directory together. MonoGame's DesktopGL Player requires `SDL2.dll` alongside the Player; do not copy out only the `.exe`. Self-contained publish includes the .NET runtime, but does not guarantee portability to machines missing required Windows graphics/native prerequisites. The current Player targets `net6.0`, which is out of support; report this when relevant rather than silently changing the target framework.

## Launch and verify

Pass the fully qualified path to the package (quote paths with spaces):

```powershell
& .\artifacts\player-win-x64\Mono3DGameEngine.Player.exe 'C:\absolute\path\to\MyGame.m3dgame'
```

Use a package built with `build --target desktop`; a generic `pack` archive might contain content the Player cannot run. The package scene loader supports cameras, first-person camera controllers, primitive renderers, and directional lights with the documented schema options. Code-facing engine features such as mesh/material PBR rendering, point/spot lights, and configurable shadow settings are not currently loaded from package scenes. A successful launch opens the game window and keeps the process running until the user exits. `--help` only verifies executable startup, not successful package loading. For an automated smoke test, capture stdout/stderr and confirm the process remains alive briefly; avoid forcibly closing an interactive window unless the test process was started by you.

If startup fails, preserve the error and diagnose the actual dependency or content issue. In particular, do not claim a package ran merely because publishing or package inspection succeeded.
