namespace TestProject_MapLarge.Services.MultiStorage;

public class StorageSelector
{
    private readonly Storages.InternalStorage _internalStorage;
    private readonly Storages.ExternalStorage _externalStorage;

    public StorageSelector(
        Storages.InternalStorage internalStorage,
        Storages.ExternalStorage externalStorage)
    {
        _internalStorage = internalStorage;
        _externalStorage = externalStorage;
    }

    // Empty means internal; an unknown name is an error, never a silent fallback
    public IStorage SelectStorage(string? storage)
    {
        return storage?.Trim().ToLowerInvariant() switch
        {
            null or "" or "internal" or "internalstorage" => _internalStorage,
            "external" or "externalstorage" => _externalStorage,
            _ => throw new ArgumentException($"Unknown storage '{storage}'", nameof(storage))
        };
    }
}
