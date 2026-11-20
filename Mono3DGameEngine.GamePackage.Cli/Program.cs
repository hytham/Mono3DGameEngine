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
    return commandArgs[0] switch
    {
        "new" => RunNew(commandArgs, jsonOutput),
        "validate" => RunValidate(commandArgs, jsonOutput),
        "scene" => RunScene(commandArgs, jsonOutput),
        "script" => RunScript(commandArgs, jsonOutput),
        "asset" => RunAsset(commandArgs, jsonOutput),
        "pack" => RunPack(commandArgs, jsonOutput),
        "build" => RunBuild(commandArgs, jsonOutput),
        "package" => RunPackage(commandArgs, jsonOutput),
        _ => UsageError(jsonOutput, $"Unknown command '{commandArgs[0]}'.")
    };
}
catch (Exception exception) when (
    exception is ArgumentException or IOException or UnauthorizedAccessException or JsonException or GamePackageException)
{
    string code = exception is GamePackageException or JsonException ? "M3D101" : "M3D102";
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

static int RunValidate(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length > 2)
        return UsageError(jsonOutput, "validate accepts at most one project directory.");
    GameProjectValidationResult result = GameProjectService.Validate(
        commandArgs.Length == 2 ? commandArgs[1] : Environment.CurrentDirectory);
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

static int RunScene(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length < 2)
        return UsageError(jsonOutput, "scene requires the create or object subcommand.");
    if (commandArgs[1] == "create")
    {
        if (commandArgs.Length < 4)
            return UsageError(jsonOutput, "scene create requires a project directory and scene name.");
        bool entry = commandArgs.Skip(4).SequenceEqual(new[] { "--entry" });
        if (commandArgs.Length > 4 && !entry)
            return UsageError(jsonOutput, "scene create accepts only --entry after the scene name.");
        string path = GameAuthoringService.CreateScene(commandArgs[2], commandArgs[3], entry);
        WriteSuccess(jsonOutput, new { command = "scene create", scene = path, entryScene = entry });
        return 0;
    }

    if (commandArgs[1] == "object" && commandArgs.Length >= 3 && commandArgs[2] == "add")
    {
        if (commandArgs.Length < 5)
            return UsageError(jsonOutput, "scene object add requires a project directory and scene path.");
        string? name = null;
        string? component = null;
        float[]? position = null;
        for (int index = 5; index < commandArgs.Length; index++)
        {
            string option = commandArgs[index];
            if (option is not ("--name" or "--component" or "--position") || ++index >= commandArgs.Length)
                return UsageError(jsonOutput, $"Invalid scene object option '{option}'.");
            string value = commandArgs[index];
            if (option == "--name") name = value;
            else if (option == "--component") component = value;
            else
            {
                string[] parts = value.Split(',');
                if (parts.Length != 3 || !parts.All(part => float.TryParse(part, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out _)))
                    return UsageError(jsonOutput, "--position must be three comma-separated numbers.");
                position = parts.Select(part => float.Parse(part, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
            }
        }
        if (string.IsNullOrWhiteSpace(name))
            return UsageError(jsonOutput, "scene object add requires --name.");
        GameAuthoringService.AddGameObject(commandArgs[3], commandArgs[4], name, component, position);
        WriteSuccess(jsonOutput, new { command = "scene object add", scene = commandArgs[4], name, component });
        return 0;
    }

    return UsageError(jsonOutput, "Unsupported scene subcommand.");
}

static int RunScript(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length < 4 || commandArgs[1] != "create")
        return UsageError(jsonOutput, "script create requires a project directory and script path.");
    string template = "basic";
    if (commandArgs.Length > 4)
    {
        if (commandArgs.Length != 6 || commandArgs[4] != "--template")
            return UsageError(jsonOutput, "script create accepts [--template basic].");
        template = commandArgs[5];
    }
    string path = GameAuthoringService.CreateScript(commandArgs[2], commandArgs[3], template);
    WriteSuccess(jsonOutput, new { command = "script create", script = path, template });
    return 0;
}

static int RunAsset(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length < 4 || commandArgs[1] != "add")
        return UsageError(jsonOutput, "asset add requires a project directory and source file.");
    string? targetPath = null;
    if (commandArgs.Length > 4)
    {
        if (commandArgs.Length != 6 || commandArgs[4] != "--name")
            return UsageError(jsonOutput, "asset add accepts [--name <project-relative-path>].");
        targetPath = commandArgs[5];
    }
    string path = GameAuthoringService.AddAsset(commandArgs[2], commandArgs[3], targetPath);
    WriteSuccess(jsonOutput, new { command = "asset add", asset = path });
    return 0;
}

static int RunPack(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length != 3)
        return UsageError(jsonOutput, "pack requires a project directory and output package path.");
    (string path, int count) = GameAuthoringService.Pack(commandArgs[1], commandArgs[2]);
    WriteSuccess(jsonOutput, new { command = "pack", output = path, fileCount = count });
    return 0;
}

static int RunBuild(string[] commandArgs, bool jsonOutput)
{
    if (commandArgs.Length != 5 || commandArgs[1] != "--target")
        return UsageError(jsonOutput, "build syntax: build --target <target> <project-directory> <output.m3dgame>.");
    string path = GameAuthoringService.Build(commandArgs[3], commandArgs[2], commandArgs[4]);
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
    Console.WriteLine("  m3dgame validate [project-dir] [--json]");
    Console.WriteLine("  m3dgame scene create <project-dir> <scene-name> [--entry] [--json]");
    Console.WriteLine("  m3dgame scene object add <project-dir> <scene-path> --name <name> [--component <type>] [--position x,y,z]");
    Console.WriteLine("  m3dgame script create <project-dir> <script-path.lua> [--template basic]");
    Console.WriteLine("  m3dgame asset add <project-dir> <source-file> [--name <project-relative-path>]");
    Console.WriteLine("  m3dgame pack <project-dir> <output.m3dgame> [--json]");
    Console.WriteLine("  m3dgame build --target <target> <project-dir> <output.m3dgame> [--json]");
    Console.WriteLine("  m3dgame package inspect <package.m3dgame> [--json]");
}
