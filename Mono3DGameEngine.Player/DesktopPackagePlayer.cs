using System;
using System.Collections.Generic;
using System.Linq;
using Mono3DGameEngine.Game;
using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.Scene;

internal static class DesktopPackagePlayer
{
    public const string RuntimeApiVersion = "1.0.0";

    private static readonly HashSet<string> SupportedCapabilities = new(StringComparer.Ordinal)
    {
        "desktop-player",
        "scene-json-v1"
    };

    public static void ValidatePackageCompatibility(GamePackageManifest manifest)
    {
        if (!GamePackageManifestValidator.IsRuntimeApiVersionCompatible(
                manifest.RuntimeApi,
                RuntimeApiVersion))
        {
            throw new GamePackageException(
                $"Package requires Runtime API {manifest.RuntimeApi.Minimum} " +
                $"(maximum exclusive: {manifest.RuntimeApi.MaximumExclusive ?? "none"}); " +
                $"this Player provides {RuntimeApiVersion}.");
        }

        foreach (string capability in manifest.RequiredCapabilities)
        {
            if (!SupportedCapabilities.Contains(capability))
                throw new GamePackageException($"The Desktop Player does not support capability '{capability}'.");
        }

        if (manifest.Files.Any(file =>
                string.Equals(file.Kind, GamePackageFileKinds.Script, StringComparison.Ordinal)))
        {
            throw new GamePackageException(
                "This Player cannot launch packages containing scripts because Lua execution is not implemented.");
        }
    }
}

internal sealed class PackagePlayerGame : GameBase
{
    private readonly GamePackageReader _package;
    private readonly string _contentRootDirectory;
    private LoadedPackageScene _loadedScene;
    private bool _sceneContentLoadPending;

    public PackagePlayerGame(GamePackageReader package, string contentRootDirectory)
    {
        _package = package ?? throw new ArgumentNullException(nameof(package));
        _contentRootDirectory = contentRootDirectory ??
            throw new ArgumentNullException(nameof(contentRootDirectory));
        Content.RootDirectory = _contentRootDirectory;
        Window.Title = package.Manifest.Game.Title;
    }

    protected override void Initialize()
    {
        base.Initialize();

        _loadedScene = PackageSceneLoader.Load(_package);
        SceneManager.RegisterScene(_loadedScene.Name, _loadedScene.Scene);
        SceneManager.LoadScene(_loadedScene.Name);
        _loadedScene.Scene.Initialize();
        if (_sceneContentLoadPending)
        {
            _sceneContentLoadPending = false;
            _loadedScene.Scene.LoadContent();
        }
    }

    protected override void LoadContent()
    {
        base.LoadContent();
        if (_loadedScene is null)
        {
            _sceneContentLoadPending = true;
            return;
        }

        _loadedScene.Scene.LoadContent();
    }

    protected override void UnloadContent()
    {
        if (_loadedScene != null)
            foreach (GameObject gameObject in _loadedScene.Scene.GameObjects.ToArray())
                gameObject.Destroy();

        base.UnloadContent();
    }
}
