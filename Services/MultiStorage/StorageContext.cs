namespace TestProject_MapLarge.Services.MultiStorage;

public class StorageContext
{
    private readonly StorageSelector _selector;
    private IStorage _storage;

    public StorageContext(StorageSelector selector)
    {
        _selector = selector;
        _storage = selector.SelectStorage(null);
    }

    public IStorage Storage => _storage;

    public string RootPath => _storage.RootPath;

    public void SetStorage(string? storage)
    {
        _storage = _selector.SelectStorage(storage);
    }
}
