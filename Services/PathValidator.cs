namespace TestProject_MapLarge.Services;

public class PathValidator
{
    private readonly string _baseDirectory;

    public PathValidator(string baseDirectory)
    {
        _baseDirectory = Path.GetFullPath(baseDirectory);
    }

    // Check if a requested path is safe (within base directory)
    public bool IsPathSafe(string requestedPath)
    {
        var requestedPathFull = Path.GetFullPath(requestedPath);
        return requestedPathFull.StartsWith(_baseDirectory, StringComparison.OrdinalIgnoreCase);
    }
}
