using System.Text.Json;
using Mono3DGameEngine.GamePackage;

namespace Mono3DGameEngine.GameStudio;

public sealed class GameStudioProjectNotActivatedException : Exception
{
    public GameStudioProjectNotActivatedException(string message)
        : base(message)
    {
    }
}

public sealed class GameStudioProjectContext
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly string _stateFilePath;

    public GameStudioProjectContext(string? stateFilePath = null)
    {
        _stateFilePath = Path.GetFullPath(stateFilePath ?? GetDefaultStateFilePath());
    }

    public string Activate(string projectDirectory)
    {
        GameProject project = GameProjectService.LoadAndValidate(projectDirectory);
        string? stateDirectory = Path.GetDirectoryName(_stateFilePath);
        if (string.IsNullOrEmpty(stateDirectory))
            throw new IOException("The active-project state file must have a parent directory.");

        Directory.CreateDirectory(stateDirectory);
        string temporaryPath = $"{_stateFilePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(project.RootDirectory, JsonOptions));
            File.Move(temporaryPath, _stateFilePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
                File.Delete(temporaryPath);
        }

        return project.RootDirectory;
    }

    public string? GetActiveProjectDirectory()
    {
        if (!File.Exists(_stateFilePath))
            return null;

        string? projectDirectory = JsonSerializer.Deserialize<string>(File.ReadAllText(_stateFilePath), JsonOptions);
        if (string.IsNullOrWhiteSpace(projectDirectory))
            throw new IOException("The active-project state file does not contain a project directory.");
        return Path.GetFullPath(projectDirectory);
    }

    public string ResolveProjectDirectory(string? projectDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(projectDirectory))
            return Path.GetFullPath(projectDirectory);

        return GetActiveProjectDirectory() ?? throw new GameStudioProjectNotActivatedException(
            "No active GameStudio project is set. Run 'm3dgame activate [project-directory]' first.");
    }

    private static string GetDefaultStateFilePath()
    {
        string localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localApplicationData))
            throw new IOException("The user-local application data directory is unavailable; specify an active-project state file.");

        return Path.Combine(localApplicationData, "Mono3DGameEngine", "GameStudio", "active-project.json");
    }
}
