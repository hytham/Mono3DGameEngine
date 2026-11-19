using System;
using System.IO;
using Mono3DGameEngine;
using Mono3DGameEngine.GamePackage;

if (args.Length == 0)
{
    using var sampleGame = new Game1();
    sampleGame.Run();
    return;
}

if (args.Length == 1 && (args[0] == "--help" || args[0] == "-h"))
{
    PrintUsage();
    return;
}

if (args.Length != 1)
{
    PrintUsage();
    Environment.ExitCode = 2;
    return;
}

using var packageStream = File.OpenRead(args[0]);
using var package = GamePackageReader.Open(packageStream);
DesktopPackagePlayer.ValidatePackageCompatibility(package.Manifest);
using var contentMount = DesktopPackageContentMount.Create(package, "desktop");
using var packagedGame = new PackagePlayerGame(package, contentMount.ContentRootDirectory);
packagedGame.Run();

static void PrintUsage()
{
    Console.WriteLine("Usage: Mono3DGameEngine.Player [<game-package.m3dgame>]");
    Console.WriteLine("With no package argument, the built-in sample game is run.");
}
