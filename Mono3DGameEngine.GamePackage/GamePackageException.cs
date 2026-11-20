namespace Mono3DGameEngine.GamePackage;

public sealed class GamePackageException : Exception
{
    public GamePackageException(string message)
        : base(message)
    {
    }

    public GamePackageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public GamePackageException(string message, Exception innerException, string filePath)
        : base(message, innerException)
    {
        FilePath = filePath;
    }

    public GamePackageException(string message, string filePath)
        : base(message)
    {
        FilePath = filePath;
    }

    public string? FilePath { get; }
}
