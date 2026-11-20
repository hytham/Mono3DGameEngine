using System.Text.Json;
using Mono3DGameEngine.GamePackage;
using Mono3DGameEngine.GameStudio;

bool jsonOutput = args.Contains("--json", StringComparer.Ordinal);
string[] commandArgs = args.Where(argument => argument != "--json").ToArray();
if (commandArgs.Length == 0 || commandArgs[0] is "--help" or "-h" or "help")
{
    PrintUsage();
    return 0;
}

try
{
    var projectContext = new GameStudioProjectContext();
    return commandArgs[0] switch
    {
        "new" => RunNew(commandArgs, jsonOutput),
        "activate" => RunActivate(commandArgs, jsonOutput, projectContext),
        "validate" => RunValidate(commandArgs, jsonOutput, projectContext),
        "scene" => RunScene(commandArgs, jsonOutput, projectContext),
        "script" => RunScript(commandArgs, jsonOutput, projectContext),
        "asset" => RunAsset(commandArgs, jsonOutput, projectContext),
        "pack" => RunPack(commandArgs, jsonOutput, projectContext),
        "build" => RunBuild(commandArgs, jsonOutput, projectContext),
        "package" => RunPackage(commandArgs, jsonOutput),
        _ => UsageError(jsonOutput, $"Unknown command '{commandArgs[0]}'.")
    };
}
catch (Exception exception) when (
    exception is ArgumentException or IOException or UnauthorizedAccessException or JsonException or GamePackageException or GameStudioProjectNotActivatedException)
{
    string code = exception is GameStudioProjectNotActivatedException ? "M3D103" :
        exception is GamePackageException or JsonException ? "M3D101" : "M3D102";
    WriteError(jsonOutput, code, exception.Message, exception);
    return 1;
}

static int RunNew(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length < 2)
        return UsageError(jsonOutput, "new requires a project directory.");
    string? title = null;
    string? gameId = null;
    for (int index = 2; index < commandArgs.Length; index++)
    {
        string option = commandArgs[index];
        if (option is not ("--title" or "--id") || ++index >= commandArgs.Length)
            return UsageError(jsonOutput, $"Invalid new option '{option}'.");
        if (option == "--title")
            title = commandArgs[index];
        else
            gameId = commandArgs[index];
    }

    string path = GameProjectService.Create(commandArgs[1], title, gameId);
    WriteSuccess(jsonOutput, new { command = "new", projectDirectory = path });
    return 0;
}

static int RunActivate(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length > 2)
        return UsageError(jsonOutput, "activate accepts at most one project directory.");
    string path = projectContext.Activate(commandArgs.Length == 2 ? commandArgs[1] : Environment.CurrentDirectory);
    WriteSuccess(jsonOutput, new { command = "activate", projectDirectory = path });
    return 0;
}

static int RunValidate(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length > 2)
        return UsageError(jsonOutput, "validate accepts at most one project directory.");
    string projectDirectory = commandArgs.Length == 2
        ? projectContext.ResolveProjectDirectory(commandArgs[1])
        : projectContext.GetActiveProjectDirectory() ?? Environment.CurrentDirectory;
    GameProjectValidationResult result = GameProjectService.Validate(projectDirectory);
    WriteSuccess(jsonOutput, new
    {
        command = "validate",
        projectDirectory = result.ProjectDirectory,
        gameId = result.GameId,
        title = result.Title,
        entryScene = result.EntryScene,
        fileCount = result.FileCount
    });
    return 0;
}

static int RunScene(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length < 2)
        return UsageError(jsonOutput, "scene requires the create or object subcommand.");
    if (commandArgs[1] == "create")
    {
        if (commandArgs.Length < 3)
            return UsageError(jsonOutput, "scene create requires a scene name and an active project, or a project directory and scene name.");
        bool usesActiveProject = commandArgs.Length == 3 || commandArgs[3] == "--entry";
        string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[2]);
        string sceneName = usesActiveProject ? commandArgs[2] : commandArgs[3];
        int optionIndex = usesActiveProject ? 3 : 4;
        bool entry = commandArgs.Skip(optionIndex).SequenceEqual(new[] { "--entry" });
        if (commandArgs.Length > optionIndex && !entry)
            return UsageError(jsonOutput, "scene create accepts only --entry after the scene name.");
        string path = GameAuthoringService.CreateScene(projectDirectory, sceneName, entry);
        WriteSuccess(jsonOutput, new { command = "scene create", scene = path, entryScene = entry });
        return 0;
    }

    if (commandArgs[1] != "object" || commandArgs.Length < 3)
        return UsageError(jsonOutput, "Unsupported scene subcommand.");

    if (commandArgs[2] == "add")
    {
        bool usesActiveProject = commandArgs.Length >= 5 && commandArgs[4].StartsWith("--", StringComparison.Ordinal);
        int sceneIndex = usesActiveProject ? 3 : 4;
        int optionIndex = sceneIndex + 1;
        if (commandArgs.Length <= sceneIndex)
            return UsageError(jsonOutput, "scene object add requires a scene path, --name, and an active project, or a project directory and scene path.");
        string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[3]);
        string scenePath = commandArgs[sceneIndex];
        string? name = null;
        string? component = null;
        float[]? position = null;
        var seenOptions = new HashSet<string>(StringComparer.Ordinal);
        for (int index = optionIndex; index < commandArgs.Length; index++)
        {
            string option = commandArgs[index];
            if (option is not ("--name" or "--component" or "--position") || ++index >= commandArgs.Length || !seenOptions.Add(option))
                return UsageError(jsonOutput, $"Invalid or repeated scene object option '{option}'.");
            string value = commandArgs[index];
            if (option == "--name") name = value;
            else if (option == "--component") component = value;
            else if (!TryParseVector3(value, out position))
                return UsageError(jsonOutput, "--position must be three comma-separated finite numbers.");
        }
        if (string.IsNullOrWhiteSpace(name))
            return UsageError(jsonOutput, "scene object add requires --name.");
        GameAuthoringService.AddGameObject(projectDirectory, scenePath, name, component, position);
        WriteSuccess(jsonOutput, new { command = "scene object add", scene = scenePath, name, component });
        return 0;
    }

    if (commandArgs[2] == "update")
    {
        bool usesActiveProject = commandArgs.Length >= 5 && commandArgs[4].StartsWith("--", StringComparison.Ordinal);
        int sceneIndex = usesActiveProject ? 3 : 4;
        int optionIndex = sceneIndex + 1;
        if (commandArgs.Length <= sceneIndex)
            return UsageError(jsonOutput, "scene object update requires a scene path and --name, with an active project or an explicit project directory.");
        string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[3]);
        string scenePath = commandArgs[sceneIndex];
        string? name = null;
        string? newName = null;
        float[]? position = null;
        float[]? rotation = null;
        float[]? scale = null;
        bool? active = null;
        var seenOptions = new HashSet<string>(StringComparer.Ordinal);
        for (int index = optionIndex; index < commandArgs.Length; index++)
        {
            string option = commandArgs[index];
            if (option is not ("--name" or "--rename" or "--position" or "--rotation" or "--scale" or "--active") ||
                ++index >= commandArgs.Length || !seenOptions.Add(option))
                return UsageError(jsonOutput, $"Invalid or repeated scene object update option '{option}'.");
            string value = commandArgs[index];
            if (option == "--name") name = value;
            else if (option == "--rename") newName = value;
            else if (option == "--position")
            {
                if (!TryParseVector3(value, out position))
                    return UsageError(jsonOutput, "--position must be three comma-separated finite numbers.");
            }
            else if (option == "--rotation")
            {
                if (!TryParseVector3(value, out rotation))
                    return UsageError(jsonOutput, "--rotation must be three comma-separated finite numbers in degrees.");
            }
            else if (option == "--scale")
            {
                if (!TryParseVector3(value, out scale))
                    return UsageError(jsonOutput, "--scale must be three comma-separated finite numbers.");
            }
            else
            {
                if (!bool.TryParse(value, out bool parsedActive))
                    return UsageError(jsonOutput, "--active must be true or false.");
                active = parsedActive;
            }
        }
        if (string.IsNullOrWhiteSpace(name))
            return UsageError(jsonOutput, "scene object update requires --name <existing-name>.");
        if (newName is null && position is null && rotation is null && scale is null && active is null)
            return UsageError(jsonOutput, "scene object update requires at least one of --rename, --position, --rotation, --scale, or --active.");
        GameAuthoringService.UpdateGameObject(projectDirectory, scenePath, name, newName, position, rotation, scale, active);
        WriteSuccess(jsonOutput, new { command = "scene object update", scene = scenePath, name, newName });
        return 0;
    }

    if (commandArgs[2] == "remove")
    {
        bool usesActiveProject = commandArgs.Length >= 5 && commandArgs[4].StartsWith("--", StringComparison.Ordinal);
        int sceneIndex = usesActiveProject ? 3 : 4;
        int optionIndex = sceneIndex + 1;
        if (commandArgs.Length <= sceneIndex)
            return UsageError(jsonOutput, "scene object remove requires a scene path and --name, with an active project or an explicit project directory.");
        string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[3]);
        string scenePath = commandArgs[sceneIndex];
        string? name = null;
        for (int index = optionIndex; index < commandArgs.Length; index++)
        {
            string option = commandArgs[index];
            if (option != "--name" || ++index >= commandArgs.Length || name is not null)
                return UsageError(jsonOutput, $"Invalid or repeated scene object remove option '{option}'.");
            name = commandArgs[index];
        }
        if (string.IsNullOrWhiteSpace(name))
            return UsageError(jsonOutput, "scene object remove requires --name <existing-name>.");
        GameAuthoringService.RemoveGameObject(projectDirectory, scenePath, name);
        WriteSuccess(jsonOutput, new { command = "scene object remove", scene = scenePath, name });
        return 0;
    }

    if (commandArgs[2] == "component" && commandArgs.Length >= 4 && commandArgs[3] == "add")
    {
        bool usesActiveProject = commandArgs.Length >= 6 && commandArgs[5].StartsWith("--", StringComparison.Ordinal);
        int sceneIndex = usesActiveProject ? 4 : 5;
        int optionIndex = sceneIndex + 1;
        if (commandArgs.Length <= sceneIndex)
            return UsageError(jsonOutput, "scene object component add requires a scene path, --object, and --type, with an active project or an explicit project directory.");
        string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[4]);
        string scenePath = commandArgs[sceneIndex];
        string? objectName = null;
        string? componentType = null;
        var seenOptions = new HashSet<string>(StringComparer.Ordinal);
        for (int index = optionIndex; index < commandArgs.Length; index++)
        {
            string option = commandArgs[index];
            if (option is not ("--object" or "--type") || ++index >= commandArgs.Length || !seenOptions.Add(option))
                return UsageError(jsonOutput, $"Invalid or repeated scene object component option '{option}'.");
            if (option == "--object") objectName = commandArgs[index];
            else componentType = commandArgs[index];
        }
        if (string.IsNullOrWhiteSpace(objectName) || string.IsNullOrWhiteSpace(componentType))
            return UsageError(jsonOutput, "scene object component add requires --object <name> and --type <component-type>.");
        GameAuthoringService.AddGameObjectComponent(projectDirectory, scenePath, objectName, componentType);
        WriteSuccess(jsonOutput, new { command = "scene object component add", scene = scenePath, objectName, componentType });
        return 0;
    }

    return UsageError(jsonOutput, "Unsupported scene object subcommand.");
}

static bool TryParseVector3(string value, out float[] vector)
{
    string[] parts = value.Split(',');
    vector = Array.Empty<float>();
    if (parts.Length != 3)
        return false;

    var values = new float[3];
    for (int index = 0; index < parts.Length; index++)
    {
        if (!float.TryParse(parts[index], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out values[index]) ||
            !float.IsFinite(values[index]))
            return false;
    }

    vector = values;
    return true;
}

static int RunScript(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length < 3 || commandArgs[1] != "create")
        return UsageError(jsonOutput, "script create requires a script path and an active project, or a project directory and script path.");
    bool usesActiveProject = commandArgs.Length == 3 || commandArgs[3] == "--template";
    string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[2]);
    string scriptPath = usesActiveProject ? commandArgs[2] : commandArgs[3];
    int optionIndex = usesActiveProject ? 3 : 4;
    string template = "basic";
    if (commandArgs.Length > optionIndex)
    {
        if (commandArgs.Length != optionIndex + 2 || commandArgs[optionIndex] != "--template")
            return UsageError(jsonOutput, "script create accepts [--template basic].");
        template = commandArgs[optionIndex + 1];
    }
    string path = GameAuthoringService.CreateScript(projectDirectory, scriptPath, template);
    WriteSuccess(jsonOutput, new { command = "script create", script = path, template });
    return 0;
}

static int RunAsset(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length < 3 || commandArgs[1] != "add")
        return UsageError(jsonOutput, "asset add requires a source file and an active project, or a project directory and source file.");
    bool usesActiveProject = commandArgs.Length == 3 || commandArgs[3] == "--name";
    string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[2]);
    string sourceFile = usesActiveProject ? commandArgs[2] : commandArgs[3];
    int optionIndex = usesActiveProject ? 3 : 4;
    string? targetPath = null;
    if (commandArgs.Length > optionIndex)
    {
        if (commandArgs.Length != optionIndex + 2 || commandArgs[optionIndex] != "--name")
            return UsageError(jsonOutput, "asset add accepts [--name <project-relative-path>].");
        targetPath = commandArgs[optionIndex + 1];
    }
    string path = GameAuthoringService.AddAsset(projectDirectory, sourceFile, targetPath);
    WriteSuccess(jsonOutput, new { command = "asset add", asset = path });
    return 0;
}

static int RunPack(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length is not (2 or 3))
        return UsageError(jsonOutput, "pack requires an output package path and active project, or a project directory and output package path.");
    bool usesActiveProject = commandArgs.Length == 2;
    string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[1]);
    string outputPath = usesActiveProject ? commandArgs[1] : commandArgs[2];
    (string path, int count) = GameAuthoringService.Pack(projectDirectory, outputPath);
    WriteSuccess(jsonOutput, new { command = "pack", output = path, fileCount = count });
    return 0;
}

static int RunBuild(string[] commandArgs, bool jsonOutput, GameStudioProjectContext projectContext)
{
    if (commandArgs.Length is not (4 or 5) || commandArgs[1] != "--target")
        return UsageError(jsonOutput, "build syntax: build --target <target> <output.m3dgame> with an active project, or build --target <target> <project-directory> <output.m3dgame>.");
    bool usesActiveProject = commandArgs.Length == 4;
    string projectDirectory = projectContext.ResolveProjectDirectory(usesActiveProject ? null : commandArgs[3]);
    string outputPath = usesActiveProject ? commandArgs[3] : commandArgs[4];
    string path = GameAuthoringService.Build(projectDirectory, commandArgs[2], outputPath);
    WriteSuccess(jsonOutput, new { command = "build", target = commandArgs[2], output = path });
    return 0;
}

static int RunPackage(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length != 3 || commandArgs[1] != "inspect")
        return UsageError(jsonOutput, "package inspect requires a package file path.");
    using FileStream stream = File.OpenRead(commandArgs[2]);
    using GamePackageReader package = GamePackageReader.Open(stream);
    WriteSuccess(jsonOutput, new
    {
        command = "package inspect",
        game = package.Manifest.Game,
        entryScene = package.Manifest.EntryScene,
        fileCount = package.Manifest.Files.Count,
        files = package.Manifest.Files.Select(file => new { file.Path, file.Kind, file.SizeBytes, file.Sha256 })
    });
    return 0;
}

static int UsageError(bool jsonOutput, string message)
{
    WriteError(jsonOutput, "M3D001", message);
    if (!jsonOutput)
        PrintUsage();
    return 2;
}

static void WriteSuccess(bool jsonOutput, object result)
{
    if (jsonOutput)
        Console.WriteLine(JsonSerializer.Serialize(new { ok = true, result }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    else
        Console.WriteLine(JsonSerializer.Serialize(result, new JsonSerializerOptions(JsonSerializerDefaults.Web) { WriteIndented = true }));
}

static void WriteError(bool jsonOutput, string code, string message, Exception? exception = null)
{
    if (jsonOutput)
    {
        string? file = exception is GamePackageException packageException
            ? packageException.FilePath
            : exception is FileNotFoundException fileNotFound ? fileNotFound.FileName : null;
        JsonException? jsonException = exception as JsonException ?? exception?.InnerException as JsonException;
        long? line = jsonException?.LineNumber;
        long? bytePosition = jsonException?.BytePositionInLine;
        Console.Error.WriteLine(JsonSerializer.Serialize(new
        {
            ok = false,
            diagnostic = new { code, message, file, line, bytePosition }
        }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
    else
    {
        Console.Error.WriteLine($"{code}: {message}");
    }
}

static void PrintUsage()
{
    Console.WriteLine("Usage:");
    Console.WriteLine("  m3dgame new <project-dir> [--title <title>] [--id <reverse-dns-id>] [--json]");
    Console.WriteLine("  m3dgame activate [project-dir] [--json]");
    Console.WriteLine("  m3dgame validate [project-dir] [--json]");
    Console.WriteLine("  m3dgame scene create [project-dir] <scene-name> [--entry] [--json]");
    Console.WriteLine("  m3dgame scene object add [project-dir] <scene-path> --name <name> [--component <type>] [--position x,y,z]");
    Console.WriteLine("  m3dgame scene object update [project-dir] <scene-path> --name <name> [--rename <new-name>] [--position x,y,z] [--rotation x,y,z] [--scale x,y,z] [--active true|false]");
    Console.WriteLine("  m3dgame scene object remove [project-dir] <scene-path> --name <name>");
    Console.WriteLine("  m3dgame scene object component add [project-dir] <scene-path> --object <name> --type <component-type>");
    Console.WriteLine("  m3dgame script create [project-dir] <script-path.lua> [--template basic]");
    Console.WriteLine("  m3dgame asset add [project-dir] <source-file> [--name <project-relative-path>]");
    Console.WriteLine("  m3dgame pack [project-dir] <output.m3dgame> [--json]");
    Console.WriteLine("  m3dgame build --target <target> [project-dir] <output.m3dgame> [--json]");
    Console.WriteLine("  m3dgame package inspect <package.m3dgame> [--json]");
}
