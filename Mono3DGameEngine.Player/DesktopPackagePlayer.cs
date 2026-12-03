using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mono3DGameEngine.Game;
using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.Scene;
using Mono3DGameEngine.Scripting.Lua;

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

        bool containsScripts = manifest.Files.Any(file =>
            string.Equals(file.Kind, GamePackageFileKinds.Script, StringComparison.Ordinal));
        if (containsScripts)
        {
            if (manifest.ScriptRuntime == null ||
                !string.Equals(manifest.ScriptRuntime.Id, "lua", StringComparison.Ordinal) ||
                manifest.ScriptRuntime.ApiVersion != 1)
            {
                throw new GamePackageException("Lua script packages require scriptRuntime id 'lua' with apiVersion 1.");
            }
        }
    }
}

internal sealed class PackagePlayerGame : GameBase
{
    private readonly GamePackageReader _package;
    private readonly string _contentRootDirectory;
    private LoadedPackageScene _loadedScene;
    private readonly List<LuaScript> _scripts = new();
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
        LoadScripts();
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

    protected override void Update(Microsoft.Xna.Framework.GameTime gameTime)
    {
        float deltaTime = (float)gameTime.ElapsedGameTime.TotalSeconds;
        foreach (LuaScript script in _scripts)
        {
            script.SetGlobal("deltaTime", deltaTime);
            script.CallFunction("on_update", script.GetGlobal("self"), deltaTime);
        }

        base.Update(gameTime);
    }

    private void LoadScripts()
    {
        foreach (GamePackageFile file in _package.Manifest.Files)
        {
            if (!string.Equals(file.Kind, GamePackageFileKinds.Script, StringComparison.Ordinal))
                continue;

            using Stream stream = _package.OpenRead(file.Path);
            using var reader = new StreamReader(stream, leaveOpen: false);
            var script = new LuaScript(file.Path);
            LuaEngineAPI.RegisterEngineAPI(script);
            script.LoadFromString(reader.ReadToEnd());
            script.SetGlobal("self", _loadedScene?.Scene);
            script.Execute();
            script.CallFunction("on_start", _loadedScene?.Scene);
            _scripts.Add(script);
        }
    }

    protected override void UnloadContent()
    {
        if (_loadedScene != null)
            foreach (GameObject gameObject in _loadedScene.Scene.GameObjects.ToArray())
                gameObject.Destroy();

        base.UnloadContent();
    }
}
