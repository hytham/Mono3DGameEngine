using System;
using System.IO;
using Mono3DGameEngine.GamePackage;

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

string packagePath = args[0];
if (!Path.IsPathFullyQualified(packagePath))
{
    Console.Error.WriteLine("The game package path must be a fully qualified path.");
    PrintUsage();
    Environment.ExitCode = 2;
    return;
}

try
{
    using var packageStream = File.OpenRead(packagePath);
    using var package = GamePackageReader.Open(packageStream);
    DesktopPackagePlayer.ValidatePackageCompatibility(package.Manifest);
    using var contentMount = DesktopPackageContentMount.Create(package, "desktop");
    using var packagedGame = new PackagePlayerGame(package, contentMount.ContentRootDirectory);
    packagedGame.Run();
}
catch (Exception exception) when (
    exception is IOException or UnauthorizedAccessException or GamePackageException)
{
    Console.Error.WriteLine($"Unable to run game package '{packagePath}': {exception.Message}");
    Environment.ExitCode = 1;
}

static void PrintUsage()
{
    Console.WriteLine("Usage: Mono3DGameEngine.Player <full-path-to-game-package.m3dgame>");
    Console.WriteLine("Use --help to display this help.");
}
