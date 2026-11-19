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
}
