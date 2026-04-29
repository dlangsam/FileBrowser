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
        var normalizedBase = _baseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var normalizedRequested = requestedPathFull.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

        // Check exact match or starts with base + separator to prevent "/files_evil" bypass
        return normalizedRequested.Equals(normalizedBase, StringComparison.OrdinalIgnoreCase) ||
               normalizedRequested.StartsWith(normalizedBase + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}
